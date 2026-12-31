"""Erzeugt alle Bilder der GitHub-Seite: Kopf, Kacheln und Knöpfe (docs/readme-*.webp).

    python tools/make_preview.py                     # alle Bilder
    python tools/make_preview.py hero write          # nur diese
    python tools/make_preview.py --sheet ORDNER      # statt dessen Übersichten zum Prüfen

Gezeichnete Darstellungen mit erfundenen Figuren, keine Bildschirmfotos. Die Kacheln stehen
in tools/preview/cards.js und lassen sich auch direkt im Browser ansehen:
tools/preview/index.html?card=write&play

Benötigt Pillow und Playwright (pip install pillow playwright). Als Browser dient ein
installiertes Edge oder Chrome, sonst der aus "playwright install chromium"; ein anderer
lässt sich mit der Umgebungsvariable PREVIEW_BROWSER angeben.

Die README verweist auf docs/readme-<Kachel>-<VERSION>.webp. GitHub hält Bilder lange im
Zwischenspeicher: Nach einer Änderung VERSION erhöhen und die Namen in der README anpassen.
"""

import base64
import io
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image
from playwright.sync_api import Error, sync_playwright

from make_images import emblem
from webp_animation import write_animation

ROOT = Path(__file__).resolve().parent.parent
PAGE = Path(__file__).resolve().parent / "preview" / "index.html"
OUTPUT = ROOT / "docs"
VERSION = 3

CARDS = ["hero", "write", "messenger", "tells", "snooper", "range", "people", "names", "look",
         "button-install", "button-discord", "button-kofi"]
SCALE = 2      # für scharfe Schrift auf hochauflösenden Bildschirmen
STEP = 50      # Millisekunden je Bild


def launch(playwright):
    """Der erste Browser, der da ist."""
    # Ohne diesen Schalter nimmt der Browser manchmal auf, bevor alles gezeichnet ist: Dann fehlt Text.
    options = {"args": ["--run-all-compositor-stages-before-draw"]}
    if path := os.environ.get("PREVIEW_BROWSER"):
        return playwright.chromium.launch(executable_path=path, **options)
    for channel in ("msedge", "chrome", None):
        try:
            return playwright.chromium.launch(channel=channel, **options)
        except Error:
            continue
    sys.exit('Kein Browser gefunden. Einmal "playwright install chromium" ausführen.')


def open_card(browser, name, scale):
    page = browser.new_page(device_scale_factor=scale, viewport={"width": 900, "height": 600})
    page.on("pageerror", lambda error: sys.exit(f"{name}: {error}"))

    # Das Zeichen in der Größe, in der es gebraucht wird; das Bild im Plugin ist kleiner.
    data = io.BytesIO()
    emblem(146 * SCALE).save(data, "PNG")
    page.add_init_script(f"window.EMBLEM = 'data:image/png;base64,{base64.b64encode(data.getvalue()).decode()}'")
    page.goto(PAGE.as_uri())
    card = page.evaluate("name => setup(name)", name)
    page.set_viewport_size({"width": card["size"][0], "height": card["size"][1]})

    # Direkt beim Browser bestellt statt über page.screenshot: Das ist deutlich schneller. Die
    # Vergrößerung muss dann im Ausschnitt stehen, sonst kommt das Bild in einfacher Größe.
    camera = page.context.new_cdp_session(page)
    camera.send("Emulation.setDefaultBackgroundColorOverride", {"color": {"r": 0, "g": 0, "b": 0, "a": 0}})

    clip = {"x": 0, "y": 0, "width": card["size"][0], "height": card["size"][1], "scale": scale}

    def shoot(time):
        page.evaluate("time => seek(time)", time)
        shot = camera.send("Page.captureScreenshot", {"format": "png", "optimizeForSpeed": True, "clip": clip})
        return Image.open(io.BytesIO(base64.b64decode(shot["data"]))).convert("RGBA")

    return shoot, card


def render(name):
    """Alle Bilder einer Kachel; gleiche hintereinander werden zu einem längeren."""
    with sync_playwright() as playwright:
        browser = launch(playwright)
        shoot, card = open_card(browser, name, SCALE)
        path = OUTPUT / f"readme-{name}-{VERSION}.webp"
        if not card["duration"]:
            shoot(0).save(path, lossless=True, quality=100, method=6)
            return f"{path.name}: {path.stat().st_size / 1024:.0f} KB"

        images, durations, last = [], [], None
        for index in range(round(card["duration"] / STEP)):
            image = shoot((card["poster"] + index * STEP) % card["duration"])
            data = image.tobytes()
            if data == last:
                durations[-1] += STEP
                continue
            last = data
            images.append(image)
            durations.append(STEP)
        browser.close()

    write_animation(path, images, durations, STEP)
    return f"{path.name}: {len(images)} Bilder, {sum(durations) / 1000:.1f} s, {path.stat().st_size / 1024:.0f} KB"


def sheet(name, folder):
    """Zwölf Augenblicke einer Kachel auf einem Blatt."""
    with sync_playwright() as playwright:
        browser = launch(playwright)
        shoot, card = open_card(browser, name, 1)
        count = 12 if card["duration"] else 1
        images = [shoot((card["poster"] + card["duration"] * index / count) % max(1, card["duration"]))
                  for index in range(count)]
        browser.close()
    columns = min(count, 2 if card["size"][0] > 500 else 4)
    width, height = images[0].size
    result = Image.new("RGB", (columns * width, -(-count // columns) * height), "white")
    for index, image in enumerate(images):
        result.paste(image, (index % columns * width, index // columns * height), image)
    folder.mkdir(parents=True, exist_ok=True)
    result.save(folder / f"{name}.png")
    return f"{name}.png"


def main():
    arguments = sys.argv[1:]
    folder = None
    if "--sheet" in arguments:
        position = arguments.index("--sheet")
        folder = Path(arguments[position + 1])
        del arguments[position:position + 2]
    if unknown := set(arguments) - set(CARDS):
        sys.exit(f"Unbekannt: {', '.join(sorted(unknown))}. Es gibt: {', '.join(CARDS)}")

    OUTPUT.mkdir(exist_ok=True)
    names = arguments or CARDS
    with ProcessPoolExecutor(max_workers=min(4, os.cpu_count() or 1)) as pool:
        jobs = [pool.submit(sheet, name, folder) if folder else pool.submit(render, name) for name in names]
        for job in jobs:
            print(job.result(), flush=True)


if __name__ == "__main__":
    main()
