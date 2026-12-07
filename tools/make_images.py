"""Erzeugt die Grafiken des Plugins (eigene Entwürfe): Symbol und Banner-Ebenen.

Aufruf aus dem Projektordner:  python tools/make_images.py
Benötigt Pillow.
"""

import math
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUTPUT = Path(__file__).resolve().parent.parent / "RpCompanion" / "images"
SCALE = 4  # Größer zeichnen und verkleinern ergibt glatte Kanten.

NIGHT_TOP = (34, 30, 52)
NIGHT_BOTTOM = (14, 14, 22)
ORANGE_LIGHT = (255, 170, 86)
ORANGE_DARK = (224, 96, 40)
GOLD = (233, 196, 120)
PARCHMENT = (250, 244, 232)


def gradient(size, top, bottom):
    width, height = size
    column = Image.new("RGB", (1, height))
    for y in range(height):
        t = y / max(1, height - 1)
        column.putpixel((0, y), tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return column.resize(size).convert("RGBA")


def bezier(p0, p1, p2, steps=60):
    points = []
    for i in range(steps + 1):
        t = i / steps
        points.append(tuple((1 - t) ** 2 * a + 2 * (1 - t) * t * b + t ** 2 * c for a, b, c in zip(p0, p1, p2)))
    return points


def sparkle(draw, x, y, radius, colour):
    """Vierzackiger Stern."""
    points = []
    for i in range(8):
        angle = math.pi / 4 * i - math.pi / 2
        length = radius if i % 2 == 0 else radius * 0.28
        points.append((x + math.cos(angle) * length, y + math.sin(angle) * length))
    draw.polygon(points, fill=colour)


def emblem(size):
    """Sprechblase mit Schreibfeder, transparenter Hintergrund."""
    s = size * SCALE
    image = Image.new("RGBA", (s, s), (0, 0, 0, 0))

    def p(x, y):
        return (x * s, y * s)

    # Sprechblase mit Verlauf.
    mask = Image.new("L", (s, s), 0)
    m = ImageDraw.Draw(mask)
    m.rounded_rectangle([p(0.10, 0.17), p(0.82, 0.71)], radius=s * 0.17, fill=255)
    m.polygon([p(0.22, 0.65), p(0.15, 0.89), p(0.43, 0.69)], fill=255)
    shadow = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    shadow.paste((0, 0, 0, 150), (0, round(s * 0.025)), mask)
    image.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(s * 0.02)))
    image.paste(gradient((s, s), ORANGE_LIGHT, ORANGE_DARK), (0, 0), mask)

    draw = ImageDraw.Draw(image)

    # Textzeilen in der Blase.
    for y, end in ((0.33, 0.50), (0.44, 0.42), (0.55, 0.34)):
        draw.rounded_rectangle([p(0.20, y), p(end, y + 0.045)], radius=s * 0.022, fill=(120, 48, 22, 190))

    # Feder: zwei Bögen von der Spitze (unten links) zum Ende (oben rechts).
    tip, end = p(0.42, 0.80), p(0.93, 0.07)
    upper = bezier(tip, p(0.46, 0.25), end)
    lower = bezier(end, p(0.92, 0.55), p(0.50, 0.68))
    feather = upper + lower + [tip]
    draw.line(feather + [feather[0]], fill=(30, 24, 40, 255), width=round(s * 0.034), joint="curve")
    draw.polygon(feather, fill=PARCHMENT)

    # Kiel und Einschnitte.
    draw.line(bezier(tip, p(0.64, 0.45), p(0.88, 0.14)), fill=(150, 112, 78, 255), width=round(s * 0.014))
    for a, b in (((0.65, 0.47), (0.56, 0.42)), ((0.75, 0.32), (0.67, 0.27)), ((0.70, 0.41), (0.84, 0.40))):
        draw.line([p(*a), p(*b)], fill=(190, 160, 125, 255), width=round(s * 0.010))
    draw.line([tip, p(0.37, 0.88)], fill=GOLD, width=round(s * 0.022))

    sparkle(draw, s * 0.16, s * 0.11, s * 0.075, GOLD)
    return image.resize((size, size), Image.LANCZOS)


def icon():
    s = 256 * SCALE
    mask = Image.new("L", (s, s), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, s - 1, s - 1], radius=s * 0.2, fill=255)
    image = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    image.paste(gradient((s, s), NIGHT_TOP, NIGHT_BOTTOM), (0, 0), mask)
    draw = ImageDraw.Draw(image)
    inset = s * 0.025
    draw.rounded_rectangle([inset, inset, s - inset, s - inset], radius=s * 0.18, outline=GOLD, width=round(s * 0.012))
    image = image.resize((256, 256), Image.LANCZOS)
    image.alpha_composite(emblem(224), (16, 18))
    return image


# Der Banner besteht aus Ebenen, die das Plugin einzeln zeichnet und bewegt
# (Maße und Positionen passen zu Windows/AnimatedBanner.cs).
WIDTH, HEIGHT = 900, 180


def sky():
    return gradient((WIDTH, HEIGHT), NIGHT_TOP, NIGHT_BOTTOM)


def glow():
    """Weicher warmer Schein; wird im Spiel pulsierend eingeblendet."""
    size = 256
    image = Image.new("RGBA", (size, size), (255, 134, 60, 0))
    alpha = Image.new("L", (size, size), 0)
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - size / 2, y - size / 2) / (size / 2)
            alpha.putpixel((x, y), round(150 * max(0.0, 1 - d) ** 2))
    image.putalpha(alpha)
    return image


# Spruch im Banner je Sprache: Text, Schriftdatei, Größe.
SLOGANS = {
    "de": ("Deine Geschichte, deine Stimme", "georgiai.ttf", 22),
    "en": ("Your story, your voice", "georgiai.ttf", 22),
    "fr": ("Votre histoire, votre voix", "georgiai.ttf", 22),
    "ja": ("あなたの物語、あなたの声", "YuGothB.ttc", 21),
}


def foreground(language):
    """Hügel und Schriftzug, durchsichtiger Himmel."""
    w, h = WIDTH * SCALE, HEIGHT * SCALE
    image = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    rng = random.Random(14)
    for base, amplitude, colour in ((0.84, 0.10, (28, 24, 40, 255)), (0.92, 0.07, (12, 11, 18, 255))):
        phase = rng.uniform(0, 6)
        points = [(x, h * (base + amplitude * math.sin(x / w * 9 + phase) * 0.6
                           + amplitude * math.sin(x / w * 23 + phase) * 0.25)) for x in range(0, w + 1, 8)]
        draw.polygon(points + [(w, h), (0, h)], fill=colour)
    image = image.resize((WIDTH, HEIGHT), Image.LANCZOS)

    draw = ImageDraw.Draw(image)
    title = ImageFont.truetype("C:/Windows/Fonts/georgiab.ttf", 54)
    slogan, font_file, font_size = SLOGANS[language]
    subtitle = ImageFont.truetype(f"C:/Windows/Fonts/{font_file}", font_size)
    draw.text((192, 40), "RP Companion", font=title, fill=(8, 7, 14, 255))
    draw.text((190, 38), "RP Companion", font=title, fill=PARCHMENT)
    draw.line([(192, 106), (560, 106)], fill=GOLD, width=2)
    draw.text((192, 114), slogan, font=subtitle, fill=GOLD)
    return image


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    icon().save(OUTPUT / "icon.png")
    sky().save(OUTPUT / "banner_sky.png")
    glow().save(OUTPUT / "banner_glow.png")
    for language in SLOGANS:
        foreground(language).save(OUTPUT / f"banner_front_{language}.png")
    emblem(150).save(OUTPUT / "emblem.png")
    print(f"Geschrieben nach {OUTPUT}")
