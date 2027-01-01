"""Erzeugt den Vorstellungsfilm für TikTok (1080 x 1920, 66 Sekunden, englisch, mit Sprecherstimme).

    python tools/make_film.py                   # Film mit Stimme, Film ohne Stimme, Titelbild
    python tools/make_film.py --sheet           # statt dessen eine Übersicht zum Prüfen
    python tools/make_film.py --sheet 9 12.5    # einzelne Augenblicke (Sekunden)
    python tools/make_film.py --resume          # nur fehlende Bilder zeichnen, etwa nach einem Abbruch
    python tools/make_film.py --sound           # nur der Ton; vorhandene Bilder werden neu vertont
    python tools/make_film.py --serve           # zum Ansehen im Browser: /tools/film/index.html?play

Ein Märchenbuch im Kerzenlicht: Jede Funktion klappt als Kulisse aus Papier aus den Seiten. Gezeichnet
wird in drei Dimensionen mit three.js (tools/film), Bild für Bild. Alles sind Darstellungen mit erfundenen
Figuren, keine Aufnahmen aus dem Spiel; Musik und Geräusche sind eigens dafür gemacht (film/soundtrack.py),
die Stimme ist künstlich (film/narration.py).

Benötigt Pillow, Playwright, NumPy und kokoro-onnx (pip install pillow playwright numpy kokoro-onnx), dazu
ffmpeg und fluidsynth mit einem Soundfont (Debian/Ubuntu: fluidsynth musescore-general-soundfont). Außerdem:

    npm install --prefix tools/film/out three@0.188 opentype.js@1.3.4
    tools/film/out/models/: kokoro-v1.0.onnx und voices-v1.0.bin aus
        https://github.com/thewh1teagle/kokoro-onnx/releases/tag/model-files-v1.0

Zum Browser siehe make_preview.py. Das Ergebnis liegt in tools/film/out und gehört nicht ins Repository.
"""

import base64
import http.server
import io
import os
import shutil
import subprocess
import sys
import threading
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
HERE = ROOT / "tools" / "film"
OUTPUT = HERE / "out"
MODULES, MODELS, VOICE, FRAMES = OUTPUT / "node_modules", OUTPUT / "models", OUTPUT / "voice", OUTPUT / "frames"

FPS = 60
COVER = 9.3     # Sekunde des Titelbilds
WORKERS = min(4, os.cpu_count() or 1)
# Ohne Grafikkarte rechnet der Prozessor; dann dauert ein Bild rund eine Sekunde je Kern.
ARGUMENTS = ["--use-angle=swiftshader", "--use-gl=angle", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"]


class Files(http.server.SimpleHTTPRequestHandler):
    """Das Repository, und unter /modules/ die Pakete von npm."""
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map, ".js": "text/javascript"}

    def translate_path(self, path):
        if path.startswith("/modules/"):
            self.directory, path = str(MODULES), path[len("/modules"):]
        else:
            self.directory = str(ROOT)
        return super().translate_path(path)

    def log_message(self, *_):
        pass


def serve(port=0):
    server = http.server.ThreadingHTTPServer(("127.0.0.1", port), Files)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server.server_port


def launch(playwright):
    """Chromium von Playwright oder der Browser unter PREVIEW_BROWSER."""
    path = os.environ.get("PREVIEW_BROWSER")
    return playwright.chromium.launch(args=ARGUMENTS, **{"executable_path": path} if path else {})


def open_film(browser):
    page = browser.new_page(viewport={"width": 1080, "height": 1920})
    page.on("pageerror", lambda error: sys.exit(f"Film: {error}"))
    page.goto(f"http://127.0.0.1:{serve()}/tools/film/index.html")
    page.wait_for_function("window.loaded")
    film = page.evaluate("setupFilm(1)")
    camera = page.context.new_cdp_session(page)

    def shoot(time, **options):
        page.evaluate("time => seek(time)", time)
        return base64.b64decode(camera.send("Page.captureScreenshot", {"optimizeForSpeed": True, **options})["data"])

    return shoot, film


def frames(worker):
    """Jeder Arbeiter nimmt jedes n-te Bild auf; vorhandene Bilder bleiben stehen."""
    with sync_playwright() as playwright:
        browser = launch(playwright)
        shoot, film = open_film(browser)
        for index in range(worker, round(film["duration"] / 1000 * FPS), WORKERS):
            path = FRAMES / f"{index:05d}.jpg"
            if not path.exists():
                shot = shoot(index * 1000 / FPS, format="jpeg", quality=96)
                path.with_suffix(".part").write_bytes(shot)
                path.with_suffix(".part").rename(path)
        browser.close()


def encode(sound, name):
    path = OUTPUT / name
    # Das Korn aus stage.js bewahrt das Dunkle vor Stufen. Unter 72 MB nimmt TikTok die Datei auch am Handy an.
    picture = "scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p"
    subprocess.run([
        "ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", str(FRAMES / "%05d.jpg"), "-i", str(sound),
        "-vf", picture, "-c:v", "libx264", "-preset", "medium", "-crf", "19", "-maxrate", "7500k", "-bufsize", "15M", "-profile:v", "high",
        "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
        "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", "-shortest", str(path)], check=True)
    return path


def copy(picture, sound, name):
    """Dieselben Bilder mit anderem Ton."""
    path = OUTPUT / name
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(picture), "-i", str(sound), "-map", "0:v", "-map", "1:a",
                    "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", "-shortest", str(path)], check=True)
    return path


def speak():
    """Die Stimme einmal sprechen lassen; der Film braucht ihre Zeiten für die Untertitel."""
    if not (VOICE / "narration.json").exists():
        sys.path.insert(0, str(HERE))
        import narration
        narration.speak(MODELS, VOICE)


def sheet(times):
    """Augenblicke auf einem Blatt; ohne Zeiten 24, gleichmäßig verteilt."""
    with sync_playwright() as playwright:
        browser = launch(playwright)
        shoot, film = open_film(browser)
        times = times or [(index + .5) * film["duration"] / 24000 for index in range(24)]
        images = [Image.open(io.BytesIO(shoot(time * 1000, format="png"))).convert("RGB") for time in times]
        browser.close()
    columns = min(len(images), 6)
    width = min(1080, 1900 // columns)
    images = [image.resize((width, round(width * 16 / 9)), Image.LANCZOS) for image in images]
    height = images[0].height
    result = Image.new("RGB", (columns * width, -(-len(images) // columns) * height))
    for index, image in enumerate(images):
        result.paste(image, (index % columns * width, index // columns * height))
    result.save(OUTPUT / "sheet.png")
    print(OUTPUT / "sheet.png")


def sound():
    sys.path.insert(0, str(HERE))
    from soundtrack import write_soundtrack
    with sync_playwright() as playwright:
        browser = launch(playwright)
        _, film = open_film(browser)
        browser.close()
    targets = OUTPUT / "voice.wav", OUTPUT / "music.wav"
    for target, loud, peak in write_soundtrack(targets, film, VOICE):
        print(f"{Path(target).name}: {loud} LUFS, Spitze {peak} dB")
    return targets


def main():
    arguments = sys.argv[1:]
    if "--serve" in arguments:
        print(f"http://127.0.0.1:{serve(8123)}/tools/film/index.html?play")
        return threading.Event().wait()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    speak()
    if "--sheet" in arguments:
        return sheet([float(entry) for entry in arguments if entry.replace(".", "", 1).isdigit()])

    if "--sound" not in arguments:
        if "--resume" not in arguments:
            shutil.rmtree(FRAMES, ignore_errors=True)
        FRAMES.mkdir(exist_ok=True)
        with ProcessPoolExecutor(WORKERS) as pool:
            list(pool.map(frames, range(WORKERS)))
    spoken, music = sound()
    film = encode(spoken, "rp-companion-film.mp4")
    for path in (film, copy(film, music, "rp-companion-film-no-voice.mp4")):
        print(f"{path.name}: {path.stat().st_size / 1024 / 1024:.1f} MB")
    Image.open(FRAMES / f"{round(COVER * FPS):05d}.jpg").save(OUTPUT / "rp-companion-cover.png")


if __name__ == "__main__":
    main()
