"""Erzeugt das Vorstellungsvideo: hochkant für TikTok (1080 x 1920) und quer für X (1920 x 1080).

    python tools/make_video.py                    # beide Formate, 60 Bilder je Sekunde
    python tools/make_video.py tiktok             # nur dieses
    python tools/make_video.py --sheet            # statt dessen Übersichten zum Prüfen
    python tools/make_video.py --sheet x 9 12.5   # einzelne Augenblicke (Sekunden)

Gezeichnete Darstellungen mit erfundenen Figuren. Durch die hochkante Fassung führt eine Viera,
freigestellt aus einem Bildschirmfoto (presenter.js); in der queren kommt sie noch nicht vor. Die
Szenen stehen in tools/video/video.js und lassen sich auch direkt im Browser ansehen:
tools/video/index.html?format=tiktok&play

Musik und Stimme sind eigens dafür berechnet (make_soundtrack.py, make_narration.py), es gibt
also keine fremden Aufnahmen.

Benötigt Pillow, Playwright und NumPy (pip install pillow playwright numpy) sowie ffmpeg.
Zum Browser siehe make_preview.py. Das Ergebnis liegt in tools/video/out und gehört nicht ins
Repository.
"""

import base64
import io
import os
import shutil
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright

from make_preview import launch
from make_soundtrack import write_soundtrack

HERE = Path(__file__).resolve().parent / "video"
PAGE = HERE / "index.html"
OUTPUT = HERE / "out"

FORMATS = ["tiktok", "x"]
FPS = 60
SCALE = 1.5     # größer aufnehmen und verkleinern: Langsam bewegte Schrift zittert dann nicht
WORKERS = min(4, os.cpu_count() or 1)


def open_video(browser, name, scale):
    page = browser.new_page(device_scale_factor=scale, viewport={"width": 1920, "height": 1920})
    page.on("pageerror", lambda error: sys.exit(f"{name}: {error}"))
    page.goto(PAGE.as_uri())
    video = page.evaluate("name => setupVideo(name)", name)
    width, height = video["size"]
    page.set_viewport_size({"width": width, "height": height})
    camera = page.context.new_cdp_session(page)
    clip = {"x": 0, "y": 0, "width": width, "height": height, "scale": scale}

    def shoot(time, **options):
        page.evaluate("time => seek(time)", time)
        shot = camera.send("Page.captureScreenshot", {"clip": clip, "optimizeForSpeed": True, **options})
        return base64.b64decode(shot["data"])

    return shoot, video


def frames(name, worker, folder):
    """Jeder Arbeiter nimmt jedes n-te Bild auf."""
    with sync_playwright() as playwright:
        browser = launch(playwright)
        shoot, video = open_video(browser, name, SCALE)
        count = round(video["duration"] / 1000 * FPS)
        for index in range(worker, count, WORKERS):
            (folder / f"{index:05d}.jpg").write_bytes(shoot(index * 1000 / FPS, format="jpeg", quality=97))
        browser.close()
    return video


def render(name):
    folder = OUTPUT / f"frames-{name}"
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True)
    with ProcessPoolExecutor(max_workers=WORKERS) as pool:
        video = [job.result() for job in [pool.submit(frames, name, worker, folder) for worker in range(WORKERS)]][0]

    sound = OUTPUT / f"{name}.wav"
    write_soundtrack(sound, video)
    width, height = video["size"]
    path = OUTPUT / f"rp-companion-{name}.mp4"
    # Etwas Korn, sonst bekommt der dunkle Himmel nach dem Hochladen sichtbare Stufen.
    picture = (f"scale={width}:{height}:flags=lanczos:in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,"
               "noise=c0s=3:c0f=t,format=yuv420p")
    subprocess.run([
        "ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", str(folder / "%05d.jpg"), "-i", str(sound),
        "-vf", picture, "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-maxrate", "20M", "-bufsize", "40M", "-profile:v", "high",
        "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
        "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", "-shortest", str(path)], check=True)
    shutil.rmtree(folder)
    return f"{path.name}: {video['duration'] / 1000:.0f} s, {path.stat().st_size / 1024 / 1024:.1f} MB"


def sheet(name, times):
    """Augenblicke auf einem Blatt; ohne Zeiten 24, gleichmäßig verteilt."""
    with sync_playwright() as playwright:
        browser = launch(playwright)
        shoot, video = open_video(browser, name, 1)
        times = times or [(index + .5) * video["duration"] / 24000 for index in range(24)]
        images = [Image.open(io.BytesIO(shoot(time * 1000, format="png"))).convert("RGB") for time in times]
        browser.close()
    columns = min(len(images), 6 if name == "tiktok" else 3)
    width = min(images[0].width, 1900 // columns)
    images = [image.resize((width, round(image.height * width / image.width)), Image.LANCZOS) for image in images]
    height = images[0].height
    result = Image.new("RGB", (columns * width, -(-len(images) // columns) * height))
    for index, image in enumerate(images):
        result.paste(image, (index % columns * width, index // columns * height))
    OUTPUT.mkdir(parents=True, exist_ok=True)
    result.save(OUTPUT / f"sheet-{name}.png")
    return f"sheet-{name}.png"


def main():
    arguments = sys.argv[1:]
    names = [name for name in FORMATS if name in arguments] or FORMATS
    times = [float(entry) for entry in arguments if entry.replace(".", "", 1).isdigit()]
    if unknown := [entry for entry in arguments if entry not in FORMATS + ["--sheet"] and not entry.replace(".", "", 1).isdigit()]:
        sys.exit(f"Unbekannt: {', '.join(unknown)}")
    for name in names:
        print(sheet(name, times) if "--sheet" in arguments else render(name), flush=True)


if __name__ == "__main__":
    main()
