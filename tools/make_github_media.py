"""Erzeugt den bewegten Banner für die GitHub-Seite (docs/banner-en-2.webp).

    python tools/make_github_media.py

Der Banner zeigt dieselben Effekte wie das Plugin, aber als nahtlose Schleife.
Die Chat-Vorschau darunter erzeugt tools/make_preview.py. Benötigt Pillow.
"""

import math
from pathlib import Path

from PIL import Image, ImageDraw

from make_images import GOLD, HEIGHT, WIDTH, emblem, foreground, glow, sky, sparkle

OUTPUT = Path(__file__).resolve().parent.parent / "docs"

STAR = (255, 245, 222)
EMBER = (255, 158, 71)
WINDOW = (19, 18, 27)


def noise(index, channel):
    """Fester Pseudozufall 0 bis 1."""
    value = math.sin(index * 12.9898 + channel * 78.233) * 43758.547
    return value - math.floor(value)


# --- Banner -----------------------------------------------------------------

BANNER_SECONDS = 8
BANNER_FPS = 50  # 20 ms je Bild; kürzere Dauern bremsen Browser aus
SUPER = 4        # so viel größer werden die Teilchen gezeichnet


def shifted(image, size, dx, dy, zoom=1.0):
    """Legt ein Bild auf eine Fläche, auf Bruchteile von Pixeln genau (sonst ruckelt es)."""
    premultiplied = image.convert("RGBa")
    return premultiplied.transform(
        size, Image.AFFINE, (1 / zoom, 0, -dx / zoom, 0, 1 / zoom, -dy / zoom),
        resample=Image.BICUBIC).convert("RGBA")


def particles():
    return Image.new("RGBA", (WIDTH * SUPER, HEIGHT * SUPER), (0, 0, 0, 0))


def dot(draw, x, y, radius, colour):
    draw.ellipse([(x - radius) * SUPER, (y - radius) * SUPER, (x + radius) * SUPER, (y + radius) * SUPER],
                 fill=colour)


def banner_frames():
    base_sky = sky()
    base_glow = glow()
    front = foreground("en")
    symbol = emblem(150)
    count = BANNER_SECONDS * BANNER_FPS

    # Übergang nach unten wie im Einstellungsfenster.
    fade = Image.new("RGBA", (WIDTH, 40), (*WINDOW, 0))
    for y in range(40):
        ImageDraw.Draw(fade).line([(0, y), (WIDTH, y)], fill=(*WINDOW, round(255 * y / 39)))

    for frame in range(count):
        # Alle Bewegungen laufen ganzzahlig oft je Schleife, damit sie nahtlos ist.
        turn = frame / count
        wave = lambda cycles, phase=0.0: math.sin(2 * math.pi * (cycles * turn + phase))

        image = base_sky.copy()

        layer = particles()
        draw = ImageDraw.Draw(layer)
        for i in range(90):
            twinkle = 0.5 + 0.5 * wave(1 + int(noise(i, 3) * 3), noise(i, 5))
            dot(draw, noise(i, 1) * WIDTH, noise(i, 2) * HEIGHT * 0.82, 0.6 + 1.3 * noise(i, 6),
                (*STAR, round(255 * (0.15 + 0.65 * twinkle))))

        for i, (x, y, radius) in enumerate(((630, 40, 12), (792, 68, 8), (513, 25, 6), (855, 22, 5))):
            beat = 0.5 + 0.5 * wave(3, i * 0.27)
            sparkle(draw, x * SUPER, y * SUPER, radius * (0.65 + 0.5 * beat) * SUPER,
                    (*GOLD, round(255 * (0.5 + 0.5 * beat))))

        # Eine Sternschnuppe je Schleife.
        progress = (turn * BANNER_SECONDS - 2.0) / 1.1
        if 0 <= progress <= 1:
            head = (780 - 230 * progress, 12 + 90 * progress)
            visible = math.sin(progress * math.pi)
            for i in range(16):
                strength = 1 - i / 16
                start = (head[0] + 230 * 0.012 * i, head[1] - 90 * 0.012 * i)
                end = (head[0] + 230 * 0.012 * (i + 1), head[1] - 90 * 0.012 * (i + 1))
                draw.line([(start[0] * SUPER, start[1] * SUPER), (end[0] * SUPER, end[1] * SUPER)],
                          fill=(*STAR, round(255 * visible * strength)), width=max(1, round(8.8 * strength)))
        image.alpha_composite(layer.resize((WIDTH, HEIGHT), Image.LANCZOS))

        pulse = 0.5 + 0.5 * wave(2)
        zoom = (150 + 14 * pulse) * 2 / base_glow.width
        light = shifted(base_glow, (WIDTH, HEIGHT), 97 - base_glow.width * zoom / 2,
                        90 - base_glow.height * zoom / 2, zoom)
        light.putalpha(light.getchannel("A").point(lambda a: round(a * (0.55 + 0.45 * pulse))))
        image.alpha_composite(light)

        image.alpha_composite(front)
        image.alpha_composite(fade, (0, HEIGHT - 40))

        embers = particles()
        draw = ImageDraw.Draw(embers)
        for i in range(16):
            life = (turn * (1 + int(noise(i, 9) * 2)) + noise(i, 10)) % 1.0
            dot(draw, 35 + 130 * noise(i, 11) + wave(2, i / 7) * 5, 170 - life * 140, 1 + 1.4 * (1 - life),
                (*EMBER, round(255 * math.sin(life * math.pi) * 0.75)))
        image.alpha_composite(embers.resize((WIDTH, HEIGHT), Image.LANCZOS))

        image.alpha_composite(shifted(symbol, (WIDTH, HEIGHT), 22, 12 + wave(2) * 4))
        yield image.convert("RGB")


def save(path, frames, durations, quality):
    # Ohne "minimize_size": Das hinterlässt eckige Spuren um den Lichtschein.
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=durations,
                   loop=0, quality=quality, method=4)
    print(f"{path.name}: {len(frames)} Bilder, {path.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    OUTPUT.mkdir(exist_ok=True)

    frames = list(banner_frames())
    save(OUTPUT / "banner-en-2.webp", frames, 1000 // BANNER_FPS, 86)
