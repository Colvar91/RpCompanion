"""Schreibt bewegte WebP-Bilder, klein und ohne Spuren.

Pillow kann das nur ganz verlustfrei (sauber, aber mehrfach so groß) oder ganz verlustbehaftet;
dann hält der Encoder ähnliche Pixel für unverändert, und Verblassendes bleibt als Geist stehen.
Hier wird jedes Teilbild einzeln kodiert, und Änderungen werden genau verglichen:

- Bewegung darf ungenau sein, sie ist nach einem Augenblick vorbei.
- Was danach stehen bleibt, wird sauber nachgezeichnet.
"""

import io
import struct

from PIL import Image, ImageChops

MOTION_QUALITY = 50
STILL_QUALITY = 92
FEW_PIXELS = 0.12   # bis zu diesem Anteil geänderter Pixel lohnt sich der Versuch, verlustfrei zu speichern


def encode(image, **options):
    """Die Bilddaten eines Standbilds ohne die Hülle der Datei."""
    data = io.BytesIO()
    image.save(data, "WEBP", **options)
    raw = data.getvalue()
    chunks, position = b"", 12
    while position < len(raw):
        name, size = raw[position:position + 4], struct.unpack_from("<I", raw, position + 4)[0]
        end = position + 8 + size + size % 2
        if name in (b"ALPH", b"VP8 ", b"VP8L"):
            chunks += raw[position:end]
        position = end
    return chunks


def lossy(image, quality):
    return encode(image, quality=quality, alpha_quality=100, method=4)


def lossless(image, mask):
    """Nur die Pixel der Maske, der Rest bleibt durchsichtig."""
    patch = Image.new("RGBA", image.size, (0, 0, 0, 0))
    patch.paste(image, (0, 0), mask)
    return encode(patch, lossless=True, quality=40, method=3)


def changed(before, after):
    """Maske der Pixel, die sich unterscheiden."""
    red, green, blue, alpha = ImageChops.difference(before, after).split()
    mask = ImageChops.lighter(ImageChops.lighter(red, green), ImageChops.lighter(blue, alpha))
    return mask.point(lambda value: 255 if value else 0)


def chunk(name, data):
    return name + struct.pack("<I", len(data)) + data + b"\0" * (len(data) % 2)


def three(value):
    return struct.pack("<I", value)[:3]


def write_animation(path, images, durations, step):
    """images: RGBA-Bilder gleicher Größe; durations: Millisekunden; step: kürzeste Dauer."""
    width, height = images[0].size
    rough = Image.new("L", (width, height), 0)   # wo gerade nur Ungenaues steht
    frames = [((0, 0, width, height), durations[0], True, lossy(images[0], STILL_QUALITY))]
    for before, image, duration in zip(images, images[1:], durations[1:]):
        moving = duration <= 2 * step
        mask = changed(before, image)
        if not moving:
            mask = ImageChops.lighter(mask, rough)
        left, top, right, bottom = mask.getbbox()
        box = (left & ~1, top & ~1, right, bottom)   # WebP kennt nur gerade Anfänge
        part, few = image.crop(box), mask.crop(box)

        share = few.histogram()[255] / (few.width * few.height)
        exact = lossless(part, few) if not moving or share < FEW_PIXELS else None
        fast = lossy(part, MOTION_QUALITY if moving else STILL_QUALITY)
        if exact is not None and len(exact) <= len(fast):
            frames.append((box, duration, False, exact))
            rough.paste(0, box, few)
        else:
            frames.append((box, duration, True, fast))
            rough.paste(255 if moving else 0, box)

    body = chunk(b"VP8X", bytes([0x02 | 0x10, 0, 0, 0]) + three(width - 1) + three(height - 1))
    body += chunk(b"ANIM", struct.pack("<IH", 0, 0))
    for (left, top, right, bottom), duration, replace, data in frames:
        header = three(left // 2) + three(top // 2) + three(right - left - 1) + three(bottom - top - 1) + three(duration)
        body += chunk(b"ANMF", header + bytes([0x02 if replace else 0]) + data)
    path.write_bytes(b"RIFF" + struct.pack("<I", len(body) + 4) + b"WEBP" + body)
