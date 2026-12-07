"""Erzeugt die bewegten Bilder für die GitHub-Seite (docs/banner.webp, docs/chat.webp).

    python tools/make_github_media.py

Der Banner zeigt dieselben Effekte wie das Plugin, aber als nahtlose Schleife.
Die Chat-Vorschau ist eine gezeichnete Darstellung mit erfundenen Figuren,
kein Bildschirmfoto. Benötigt Pillow.
"""

import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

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
BANNER_FPS = 18


def banner_frames():
    base_sky = sky()
    base_glow = glow()
    front = foreground("de")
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

        # Sterne auf doppelter Größe zeichnen, das glättet die Ränder.
        layer = Image.new("RGBA", (WIDTH * 2, HEIGHT * 2), (0, 0, 0, 0))
        draw = ImageDraw.Draw(layer)
        for i in range(90):
            x = noise(i, 1) * WIDTH * 2
            y = noise(i, 2) * HEIGHT * 2 * 0.82
            twinkle = 0.5 + 0.5 * wave(1 + int(noise(i, 3) * 4), noise(i, 5))
            r = (0.6 + 1.3 * noise(i, 6)) * 2
            draw.ellipse([x - r, y - r, x + r, y + r], fill=(*STAR, round(255 * (0.15 + 0.65 * twinkle))))

        for i, (x, y, radius) in enumerate(((630, 40, 12), (792, 68, 8), (513, 25, 6), (855, 22, 5))):
            beat = 0.5 + 0.5 * wave(3, i * 0.27)
            sparkle(draw, x * 2, y * 2, radius * (0.65 + 0.5 * beat) * 2, (*GOLD, round(255 * (0.5 + 0.5 * beat))))

        # Eine Sternschnuppe je Schleife.
        progress = (turn * BANNER_SECONDS - 2.0) / 0.9
        if 0 <= progress <= 1:
            head = (780 - 230 * progress, 12 + 90 * progress)
            visible = math.sin(progress * math.pi)
            for i in range(8):
                strength = 1 - i / 8
                start = (head[0] + 230 * 0.025 * i, head[1] - 90 * 0.025 * i)
                end = (head[0] + 230 * 0.025 * (i + 1), head[1] - 90 * 0.025 * (i + 1))
                draw.line([(start[0] * 2, start[1] * 2), (end[0] * 2, end[1] * 2)],
                          fill=(*STAR, round(255 * visible * strength)), width=max(1, round(4.4 * strength)))
        image.alpha_composite(layer.resize((WIDTH, HEIGHT), Image.LANCZOS))

        pulse = 0.5 + 0.5 * wave(2)
        size = round((150 + 14 * pulse) * 2)
        light = base_glow.resize((size, size), Image.BILINEAR)
        light.putalpha(light.getchannel("A").point(lambda a: round(a * (0.55 + 0.45 * pulse))))
        glow_layer = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))
        glow_layer.paste(light, (97 - size // 2, 90 - size // 2))
        image.alpha_composite(glow_layer)

        image.alpha_composite(front)
        image.alpha_composite(fade, (0, HEIGHT - 40))

        embers = Image.new("RGBA", (WIDTH * 2, HEIGHT * 2), (0, 0, 0, 0))
        draw = ImageDraw.Draw(embers)
        for i in range(16):
            life = (turn * (1 + int(noise(i, 9) * 2)) + noise(i, 10)) % 1.0
            x = (35 + 130 * noise(i, 11) + wave(2, i / 7) * 5) * 2
            y = (170 - life * 140) * 2
            r = (1 + 1.4 * (1 - life)) * 2
            draw.ellipse([x - r, y - r, x + r, y + r], fill=(*EMBER, round(255 * math.sin(life * math.pi) * 0.75)))
        image.alpha_composite(embers.resize((WIDTH, HEIGHT), Image.LANCZOS))

        image.alpha_composite(symbol, (22, 12 + round(wave(2) * 4)))
        yield image.convert("RGB")


# --- Chat-Vorschau ------------------------------------------------------------

CHAT_SIZE = (900, 330)
CHAT_FPS = 12

ORANGE = (255, 128, 64)
WHITE = (247, 247, 247)
MUTED = (140, 138, 158)
ACCENT = (230, 120, 51)


def font(name, size):
    return ImageFont.truetype(f"C:/Windows/Fonts/{name}", size)


TEXT = font("segoeui.ttf", 18)
SMALL = font("segoeui.ttf", 15)
BOLD = font("segoeuib.ttf", 16)

# Je Zeile: Uhrzeit und farbige Abschnitte.
HISTORY = [
    ("20:14", [("Aria Wind lehnt sich an den Tresen. ", ORANGE), ("\"Einen Met, bitte.\"", WHITE)]),
    ("20:14", [("Bo Berg: Kommt sofort! ", WHITE), ("*greift nach dem Krug*", ORANGE)]),
    ("20:15", [("Aria Wind: Du bist ein Schatz. ", WHITE), ("<lächelt>", ORANGE)]),
]

TYPED = "/em stößt mit dem Krug an. \"Auf die Freundschaft!\""
REPLY = ("20:15", [("Aria Wind stößt mit dem Krug an. ", ORANGE), ("\"Auf die Freundschaft!\"", WHITE)])


def segments_of_typed(text):
    """Färbt den getippten Emote-Befehl wie das Eingabefeld: Rede weiß, Rest orange."""
    quote = text.find("\"")
    if quote < 0:
        return [(text, ORANGE)]
    return [(text[:quote], ORANGE), (text[quote:], WHITE)]


def draw_segments(draw, x, y, segments, face=TEXT):
    for text, colour in segments:
        draw.text((x, y), text, font=face, fill=colour)
        x += draw.textlength(text, font=face)
    return x


def chat_frame(visible, typed, cursor):
    width, height = CHAT_SIZE
    image = Image.new("RGB", CHAT_SIZE, WINDOW)
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle([0, 0, width - 1, height - 1], radius=12, outline=(70, 61, 47))

    # Tabs: der aktive unterstrichen, ein ungelesener mit Punkt.
    x = 14
    for index, name in enumerate(("RP", "Alle", "Gruppe", "Flüstern", "Community")):
        w = draw.textlength(name, font=BOLD) + 18
        if index == 0:
            draw.rounded_rectangle([x, 10, x + w, 38], radius=5, fill=(58, 35, 29))
            draw.rectangle([x + 9, 36, x + w - 9, 38], fill=ACCENT)
        draw.text((x + 9, 13), name, font=BOLD, fill=WHITE if index == 0 else (GOLD if name == "Flüstern" else MUTED))
        if name == "Flüstern":
            draw.ellipse([x + w - 7, 12, x + w - 1, 18], fill=ACCENT)
        x += w + 4
    draw.line([(12, 46), (width - 12, 46)], fill=(70, 61, 47))

    draw.rounded_rectangle([12, 56, width - 12, height - 56], radius=8, fill=(12, 11, 18))
    y = 72
    for time, segments in visible:
        draw.text((26, y + 2), time, font=SMALL, fill=MUTED)
        draw_segments(draw, 78, y, segments)
        y += 36

    # Eingabezeile.
    top = height - 44
    draw.rounded_rectangle([12, top, 88, top + 32], radius=7, fill=(51, 46, 70))
    draw.text((28, top + 5), "Sagen", font=SMALL, fill=WHITE)
    draw.rounded_rectangle([96, top, width - 12, top + 32], radius=7, fill=(40, 37, 55))
    if typed:
        end = draw_segments(draw, 108, top + 3, segments_of_typed(typed))
    else:
        end = 108
        draw.text((108, top + 3), "Nachricht schreiben ...", font=TEXT, fill=MUTED)
    if cursor:
        draw.line([(end + 1, top + 7), (end + 1, top + 25)], fill=WHITE, width=2)
    return image


def chat_frames():
    """Liefert (Bild, Dauer in Millisekunden)."""
    step = 1000 // CHAT_FPS

    # Der Verlauf baut sich auf.
    for count in range(len(HISTORY) + 1):
        yield chat_frame(HISTORY[:count], "", False), 900

    # Tippen.
    for length in range(1, len(TYPED) + 1):
        yield chat_frame(HISTORY, TYPED[:length], True), step
    for blink in range(4):
        yield chat_frame(HISTORY, TYPED, blink % 2 == 0), 300

    # Absenden und stehen lassen.
    yield chat_frame(HISTORY + [REPLY], "", False), 3500


def save(path, frames, durations):
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=durations,
                   loop=0, quality=82, method=4)
    print(f"{path.name}: {len(frames)} Bilder, {path.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    OUTPUT.mkdir(exist_ok=True)

    frames = list(banner_frames())
    save(OUTPUT / "banner.webp", frames, 1000 // BANNER_FPS)

    pairs = list(chat_frames())
    save(OUTPUT / "chat.webp", [image for image, _ in pairs], [duration for _, duration in pairs])
