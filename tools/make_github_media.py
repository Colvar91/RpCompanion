"""Erzeugt die bewegten Bilder für die GitHub-Seite (docs/banner-en-2.webp, docs/chat-en-2.webp).

    python tools/make_github_media.py

Der Banner zeigt dieselben Effekte wie das Plugin, aber als nahtlose Schleife.
Die Chat-Vorschau ist eine gezeichnete Darstellung mit erfundenen Figuren,
kein Bildschirmfoto. Benötigt Pillow.
"""

import math
import re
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


# --- Chat-Vorschau ------------------------------------------------------------

CHAT_SIZE = (900, 440)
STEP = 33  # rund 30 Bilder je Sekunde, solange sich etwas bewegt

ORANGE = (255, 128, 64)
WHITE = (247, 247, 247)
MUTED = (140, 138, 158)
ACCENT = (230, 120, 51)
PINK = (255, 166, 204)
LINK = (250, 237, 199)
LINE = (70, 61, 47)


def font(name, size):
    return ImageFont.truetype(f"C:/Windows/Fonts/{name}", size)


TEXT = font("segoeui.ttf", 18)
SMALL = font("segoeui.ttf", 15)
BOLD = font("segoeuib.ttf", 16)
TITLE = font("segoeuib.ttf", 18)

ITEM = "Weathered Tankard"

# Nachrichten: Uhrzeit, Zeilen aus farbigen Abschnitten, Ansprache.
HISTORY = [
    ("20:14", [[("Aria Wind leans against the counter. ", ORANGE), ("\"A mead, please.\"", WHITE)]], False),
    ("20:14", [[("Bo Berg: Coming right up! ", WHITE), ("*reaches for the jug*", ORANGE)]], False),
    ("20:15", [[("Bo Berg: Found this behind the bar: ", WHITE), (ITEM, LINK)]], False),
    ("20:15", [[("Cira Moss: Aria, save me a seat! ", WHITE), ("<waves>", ORANGE)]], True),
]

EMOTE = ('raises the mug and looks around the crowded room. "To old friends, and to the ones '
         'we have yet to meet!" Then she turns towards the door and pulls out a chair. '
         '"Come on, Cira, sit with us. There is still room by the fire, and Bo is paying tonight." She laughs softly.')


def ease(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def coloured(text):
    """Wie im Plugin: Im Emote ist die Rede weiß, alles andere orange."""
    parts, speaking, start = [], False, 0
    for index, char in enumerate(text):
        if char == '"':
            if speaking:
                parts.append((text[start:index + 1], WHITE))
                start = index + 1
            else:
                parts.append((text[start:index], ORANGE))
                start = index
            speaking = not speaking
    parts.append((text[start:], WHITE if speaking else ORANGE))
    return [(piece, colour) for piece, colour in parts if piece]


def wrap(draw, segments, width, face=TEXT):
    """Bricht farbige Abschnitte an Wortgrenzen um."""
    lines, line, used = [], [], 0.0
    for text, colour in segments:
        for word in re.findall(r"\S+\s*|\s+", text):
            w = draw.textlength(word, font=face)
            if line and used + draw.textlength(word.rstrip(), font=face) > width:
                lines.append(line)
                line, used = [], 0.0
            line.append((word, colour))
            used += w
    lines.append(line)
    return lines


def draw_segments(draw, x, y, segments, face=TEXT):
    for text, colour in segments:
        draw.text((x, y), text, font=face, fill=colour)
        x += draw.textlength(text, font=face)
    return x


def draw_gear(draw, x, y):
    for step in range(8):
        a = step * math.pi / 4
        draw.line([(x + 6 * math.cos(a), y + 6 * math.sin(a)), (x + 10 * math.cos(a), y + 10 * math.sin(a))],
                  fill=MUTED, width=4)
    draw.ellipse([x - 7, y - 7, x + 7, y + 7], outline=MUTED, width=3)


def draw_eye(draw, x, y):
    draw.arc([x - 11, y - 8, x + 11, y + 12], 215, 325, fill=MUTED, width=2)
    draw.arc([x - 11, y - 12, x + 11, y + 8], 35, 145, fill=MUTED, width=2)
    draw.ellipse([x - 3, y - 3, x + 3, y + 3], fill=MUTED)


def chat_window(history, appear=1.0):
    """Das Chatfenster. Die neueste Nachricht blendet mit "appear" ein."""
    width, height = CHAT_SIZE
    image = Image.new("RGB", CHAT_SIZE, WINDOW)
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle([0, 0, width - 1, height - 1], radius=12, outline=LINE)

    # Tabs, hinter dem Trennstrich das Flüstergespräch.
    x = 14
    for index, name in enumerate(("RP", "All", "Party", "Community", None, "Bo")):
        if name is None:
            draw.line([(x + 4, 15), (x + 4, 33)], fill=MUTED)
            x += 14
            continue
        extra = 14 if name == "Bo" else 0
        w = draw.textlength(name, font=BOLD) + 18 + extra
        if index == 0:
            draw.rounded_rectangle([x, 10, x + w, 38], radius=5, fill=(58, 35, 29))
            draw.rectangle([x + 9, 36, x + w - 9, 38], fill=ACCENT)
        draw.text((x + 9, 13), name, font=BOLD, fill=WHITE if index == 0 else (PINK if name == "Bo" else MUTED))
        if name == "Bo":
            draw.ellipse([x + w - 13, 21, x + w - 7, 27], fill=PINK)
        x += w + 4
    draw_eye(draw, width - 62, 24)
    draw_gear(draw, width - 28, 24)
    draw.line([(12, 46), (width - 12, 46)], fill=LINE)

    draw.rounded_rectangle([12, 56, width - 12, height - 56], radius=8, fill=(12, 11, 18))
    y = 70
    for position, (time, lines, mention) in enumerate(history):
        strength = appear if position == len(history) - 1 else 1.0
        layer = image.copy()
        d = ImageDraw.Draw(layer)
        rows = len(lines) * 28
        if mention:
            d.rectangle([16, y - 3, width - 16, y + rows - 1], fill=(41, 35, 31))
            d.rectangle([16, y - 3, 19, y + rows - 1], fill=GOLD)
        d.text((28, y + 2), time, font=SMALL, fill=MUTED)
        for number, line in enumerate(lines):
            draw_segments(d, 80, y + number * 28, line)
        if ITEM in "".join(text for line in lines for text, _ in line):
            start = 80 + d.textlength(lines[0][0][0], font=TEXT)
            d.line([(start, y + 23), (start + d.textlength(ITEM, font=TEXT), y + 23)], fill=LINK)
        image = Image.blend(image, layer, strength)
        draw = ImageDraw.Draw(image)
        y += rows + 12

    # Eingabezeile.
    top = height - 44
    draw.rounded_rectangle([12, top, 98, top + 32], radius=7, fill=(51, 46, 70))
    draw.text((30, top + 5), "Emote", font=SMALL, fill=WHITE)
    draw.rounded_rectangle([106, top, width - 12, top + 32], radius=7, fill=(40, 37, 55))
    draw.text((118, top + 3), "Write a message ...", font=TEXT, fill=MUTED)
    return image


def pointer(image, x, y):
    draw = ImageDraw.Draw(image)
    shape = [(0, 0), (0, 18), (5, 14), (8, 21), (12, 19), (9, 13), (15, 13)]
    draw.polygon([(x + px, y + py) for px, py in shape], fill=WHITE, outline=(20, 20, 20))


def tooltip(image, strength):
    layer = image.copy()
    draw = ImageDraw.Draw(layer)
    left, top = 392, 188
    draw.rounded_rectangle([left, top, left + 300, top + 132], radius=9, fill=(24, 22, 35), outline=LINE)
    draw.rounded_rectangle([left + 12, top + 12, left + 52, top + 52], radius=6, fill=(74, 55, 38))
    draw.rounded_rectangle([left + 22, top + 21, left + 38, top + 44], radius=3, fill=(176, 134, 82))
    draw.arc([left + 31, top + 25, left + 46, top + 40], 270, 90, fill=(176, 134, 82), width=3)
    draw.text((left + 62, top + 10), ITEM, font=BOLD, fill=LINK)
    draw.text((left + 62, top + 32), "Miscellany", font=SMALL, fill=MUTED)
    draw.line([(left + 12, top + 66), (left + 288, top + 66)], fill=LINE)
    draw.text((left + 12, top + 74), "Smells faintly of honey and of", font=SMALL, fill=WHITE)
    draw.text((left + 12, top + 96), "many long evenings.", font=SMALL, fill=WHITE)
    return Image.blend(image, layer, strength)


def writing_window(image, typed, strength, cursor):
    """Das verschiebbare Schreibfenster über dem Chat."""
    layer = image.copy()
    draw = ImageDraw.Draw(layer)
    rise = round((1 - strength) * 18)
    left, top, right, bottom = 150, 190 + rise, 750, 392 + rise
    draw.rounded_rectangle([left + 4, top + 6, right + 4, bottom + 6], radius=11, fill=(5, 5, 9))
    draw.rounded_rectangle([left, top, right, bottom], radius=11, fill=(26, 24, 38), outline=(130, 110, 74))
    draw.text((left + 16, top + 10), "Emote", font=TITLE, fill=ORANGE)
    counter = f"{len(typed)}/10000" + (" (2 msgs)" if len(typed) > 255 else "")
    draw.text((right - 52 - draw.textlength(counter, font=SMALL), top + 13), counter, font=SMALL, fill=MUTED)
    draw.rounded_rectangle([right - 38, top + 9, right - 12, top + 35], radius=6, fill=(51, 46, 70))
    draw.line([(right - 30, top + 17), (right - 20, top + 27)], fill=WHITE, width=2)
    draw.line([(right - 20, top + 17), (right - 30, top + 27)], fill=WHITE, width=2)

    draw.rounded_rectangle([left + 12, top + 44, right - 12, bottom - 12], radius=8, fill=(40, 37, 55))
    lines = wrap(draw, coloured(typed), right - left - 52) if typed else [[]]
    y = top + 50
    end = left + 22
    for line in lines[-5:]:
        end = draw_segments(draw, left + 22, y, line)
        y += 26
    if cursor:
        draw.line([(end + 1, y - 22), (end + 1, y - 5)], fill=WHITE, width=2)
    return Image.blend(image, layer, strength)


def chat_frames():
    """Liefert (Bild, Dauer in Millisekunden)."""
    measure = ImageDraw.Draw(Image.new("RGB", CHAT_SIZE))

    # Der Verlauf baut sich auf.
    yield chat_window([]), 400
    for count in range(1, len(HISTORY) + 1):
        for step in range(1, 9):
            yield chat_window(HISTORY[:count], ease(step / 8)), STEP
        yield chat_window(HISTORY[:count]), 750

    # Mit der Maus auf den Gegenstand: Tooltip.
    base = chat_window(HISTORY)
    start, target = (720, 392), (452, 160)

    def move(a, b, steps):
        for step in range(steps + 1):
            t = ease(step / steps)
            yield a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t

    for x, y in move(start, target, 24):
        image = base.copy()
        pointer(image, x, y)
        yield image, STEP
    for step in range(1, 9):
        image = tooltip(base, ease(step / 8))
        pointer(image, *target)
        yield image, STEP
    yield image, 1800
    for index, (x, y) in enumerate(move(target, start, 20)):
        image = tooltip(base, 1 - ease(index / 6)) if index < 6 else base.copy()
        pointer(image, x, y)
        yield image, STEP

    # Das Schreibfenster geht auf, es wird getippt.
    for step in range(1, 11):
        yield writing_window(base, "", ease(step / 10), False), STEP
    for length in range(2, len(EMOTE) + 2, 2):
        yield writing_window(base, EMOTE[:length], 1.0, True), STEP
    for blink in range(4):
        yield writing_window(base, EMOTE, 1.0, blink % 2 == 1), 320

    # Absenden: Fenster zu, die lange Nachricht steht als ein Block im Verlauf.
    for step in range(9, 0, -1):
        yield writing_window(base, EMOTE, ease(step / 10), False), STEP

    block = wrap(measure, coloured("Aria Wind " + EMOTE), CHAT_SIZE[0] - 112)
    after = HISTORY[2:] + [("20:16", block, False)]
    for step in range(1, 11):
        yield chat_window(after, ease(step / 10)), STEP
    yield chat_window(after), 4200


def save(path, frames, durations, quality):
    # Ohne "minimize_size": Das hinterlässt eckige Spuren um den Lichtschein.
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=durations,
                   loop=0, quality=quality, method=4)
    print(f"{path.name}: {len(frames)} Bilder, {path.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    OUTPUT.mkdir(exist_ok=True)

    frames = list(banner_frames())
    save(OUTPUT / "banner-en-2.webp", frames, 1000 // BANNER_FPS, 86)

    pairs = list(chat_frames())
    save(OUTPUT / "chat-en-2.webp", [image for image, _ in pairs], [duration for _, duration in pairs], 88)
