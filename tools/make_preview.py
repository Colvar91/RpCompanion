"""Erzeugt die Bilder der GitHub-Seite: die bewegte Vorschau (docs/chat-en-4.webp) und je
Abschnitt der README ein Standbild mit Hinweisen (docs/feature-*.webp).

    python tools/make_preview.py                   # alle Bilder
    python tools/make_preview.py --frames ORDNER   # dazu stehende Bilder der Vorschau zum Prüfen

Gezeichnete Darstellungen mit erfundenen Figuren, keine Bildschirmfotos. In der Vorschau
laufen links Chat und Snooper, rechts leuchtet in einer Liste auf, welche Funktion gerade
zu sehen ist. Farben wie im Plugin (Windows/Theme.cs, Models/ChatPalette.cs). Benötigt Pillow.
"""

import math
import re
import sys
from dataclasses import dataclass, field, replace
from functools import lru_cache
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

from make_images import GOLD, NIGHT_BOTTOM, NIGHT_TOP, PARCHMENT

OUTPUT = Path(__file__).resolve().parent.parent / "docs"
W, H = 1200, 720
SS = 3       # Flächen und Symbole werden so viel größer gezeichnet und verkleinert
STEP = 33    # rund 30 Bilder je Sekunde, solange sich etwas bewegt

# --- Farben wie im Plugin ------------------------------------------------------

WINDOW = (19, 18, 27)
CHILD = (12, 11, 18)
BORDER = (66, 57, 47)
FRAME = (40, 37, 55)
BUTTON = (51, 46, 70)
POPUP = (24, 22, 34)
ACCENT = (230, 120, 51)
MUTED = (140, 138, 158)
SPEECH = (247, 247, 247)
EMOTE = (255, 128, 64)
SHOUT = (255, 166, 102)
PARTY = (115, 204, 242)
TELL = (255, 166, 204)
LINK = (250, 237, 199)
DAMAGE = (255, 140, 140)
ACTION = (255, 235, 166)
HEAL = (140, 242, 140)
BUFF = (140, 217, 255)
DEBUFF = (255, 173, 102)
SYSTEM = (170, 168, 186)


def font(name, size):
    return ImageFont.truetype(f"C:/Windows/Fonts/{name}", size)


TEXT = font("segoeui.ttf", 20)
SMALL = font("segoeui.ttf", 16)
BOLD = font("segoeuib.ttf", 18)
HEAD = font("segoeuib.ttf", 19)
NOTE = font("segoeuib.ttf", 17)
ITEM_TITLE = font("segoeuib.ttf", 21)
ITEM_NAME = font("segoeui.ttf", 20)
ITEM_TEXT = font("segoeui.ttf", 17)
LINE_H = 27

# --- Bühne -------------------------------------------------------------------

CHAT = (40, 338, 710, 686)        # links, oben, rechts, unten; je Bild umstellbar
SNOOP_H = 170
LIST_X = 770

NAMES = {"Bo Berg": "Person A", "Bo": "Person A", "Cira Moss": "Person B", "Cira": "Person B",
         "Dex Rowe": "Person C"}


def stage(size, chat):
    """Stellt Bildgröße und Lage des Chats für das nächste Bild ein."""
    global W, H, CHAT
    W, H = size
    CHAT = chat


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def ease(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


@lru_cache(maxsize=None)
def panel(w, h, radius, fill, outline=None, shadow=0, alpha=255):
    """Abgerundete Fläche mit weichem Schatten, glatt durch Verkleinern."""
    pad = shadow * 2
    big = Image.new("RGBA", ((w + 2 * pad) * SS, (h + 2 * pad) * SS), (0, 0, 0, 0))
    if shadow:
        shade = Image.new("RGBA", big.size, (0, 0, 0, 0))
        ImageDraw.Draw(shade).rounded_rectangle(
            [pad * SS, (pad + shadow // 3) * SS, (pad + w) * SS, (pad + h + shadow // 3) * SS],
            radius=radius * SS, fill=(0, 0, 0, 150))
        big = Image.alpha_composite(big, shade.filter(ImageFilter.GaussianBlur(shadow * SS * 0.6)))
    draw = ImageDraw.Draw(big)
    draw.rounded_rectangle([pad * SS, pad * SS, (pad + w) * SS - 1, (pad + h) * SS - 1],
                           radius=radius * SS, fill=fill + (alpha,),
                           outline=None if outline is None else outline + (255,), width=SS)
    return big.resize((w + 2 * pad, h + 2 * pad), Image.LANCZOS), pad


def paste_panel(image, x, y, w, h, radius, fill, outline=None, shadow=0, alpha=255):
    layer, pad = panel(round(w), round(h), radius, fill, outline, shadow, alpha)
    image.alpha_composite(layer, (round(x) - pad, round(y) - pad))


# --- Symbole (glatt gezeichnet) ---------------------------------------------------

@lru_cache(maxsize=None)
def icon(kind, colour, size=22):
    s = size * SS
    image = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    c = colour + (255,)
    lw = round(s * 0.09)
    if kind == "gear":
        cx = cy = s / 2
        for step in range(8):
            a = step * math.pi / 4
            d.line([(cx + s * 0.22 * math.cos(a), cy + s * 0.22 * math.sin(a)),
                    (cx + s * 0.42 * math.cos(a), cy + s * 0.42 * math.sin(a))], fill=c, width=round(s * 0.16))
        d.ellipse([s * 0.2, s * 0.2, s * 0.8, s * 0.8], fill=c)
        d.ellipse([s * 0.37, s * 0.37, s * 0.63, s * 0.63], fill=(0, 0, 0, 0))
    elif kind == "binoculars":
        for x in (0.28, 0.72):
            d.ellipse([s * (x - 0.2), s * 0.42, s * (x + 0.2), s * 0.82], outline=c, width=lw)
            d.rounded_rectangle([s * (x - 0.13), s * 0.16, s * (x + 0.13), s * 0.5], radius=s * 0.06, fill=c)
        d.rectangle([s * 0.4, s * 0.38, s * 0.6, s * 0.52], fill=c)
    elif kind == "eye":
        d.ellipse([s * 0.06, s * 0.24, s * 0.94, s * 0.76], outline=c, width=lw)
        d.ellipse([s * 0.36, s * 0.36, s * 0.64, s * 0.64], fill=c)
    elif kind == "mask":
        d.polygon([(s * 0.04, s * 0.38), (s * 0.5, s * 0.3), (s * 0.96, s * 0.38), (s * 0.88, s * 0.7),
                   (s * 0.6, s * 0.72), (s * 0.5, s * 0.58), (s * 0.4, s * 0.72), (s * 0.12, s * 0.7)], fill=c)
        for x in (0.3, 0.7):
            d.ellipse([s * (x - 0.1), s * 0.42, s * (x + 0.1), s * 0.58], fill=(0, 0, 0, 0))
    elif kind == "pin":
        d.polygon([(s * 0.3, s * 0.12), (s * 0.7, s * 0.12), (s * 0.62, s * 0.45), (s * 0.78, s * 0.6),
                   (s * 0.22, s * 0.6), (s * 0.38, s * 0.45)], fill=c)
        d.line([(s * 0.5, s * 0.6), (s * 0.5, s * 0.92)], fill=c, width=lw)
    elif kind == "close":
        d.line([(s * 0.25, s * 0.25), (s * 0.75, s * 0.75)], fill=c, width=lw)
        d.line([(s * 0.75, s * 0.25), (s * 0.25, s * 0.75)], fill=c, width=lw)
    elif kind == "check":
        d.line([(s * 0.18, s * 0.52), (s * 0.42, s * 0.76), (s * 0.84, s * 0.26)], fill=c, width=round(s * 0.13),
               joint="curve")
    elif kind == "diamond":
        d.polygon([(s * 0.5, s * 0.1), (s * 0.9, s * 0.5), (s * 0.5, s * 0.9), (s * 0.1, s * 0.5)], fill=c)
    elif kind == "dot":
        d.ellipse([s * 0.34, s * 0.34, s * 0.66, s * 0.66], outline=c, width=round(s * 0.07))
    elif kind == "pointer":
        shape = [(0.1, 0.05), (0.1, 0.85), (0.3, 0.67), (0.44, 0.96), (0.58, 0.9), (0.45, 0.62), (0.72, 0.62)]
        d.polygon([(x * s, y * s) for x, y in shape], fill=(255, 255, 255, 255), outline=(15, 15, 20, 255))
        d.line([(x * s, y * s) for x, y in shape + shape[:1]], fill=(15, 15, 20, 255), width=round(s * 0.05))
    return image.resize((size, size), Image.LANCZOS)


# --- Hintergrund ------------------------------------------------------------

@lru_cache(maxsize=None)
def backdrop(W, H):
    """Abendstimmung in der Taverne: dunkler Verlauf, warme Lichter, dunkle Ränder."""
    image = Image.new("RGB", (W, H))
    draw = ImageDraw.Draw(image)
    for y in range(H):
        draw.line([(0, y), (W, y)], fill=mix(NIGHT_TOP, NIGHT_BOTTOM, y / H))

    lights = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ld = ImageDraw.Draw(lights)
    for x, y, r, a in ((0.15, 0.17, 110, 70), (0.43, 0.1, 80, 55), (0.82, 0.85, 150, 60), (0.63, 0.36, 60, 35),
                       (0.28, 0.42, 50, 30), (0.93, 0.22, 90, 45), (0.5, 0.72, 120, 30)):
        x, y = x * W, y * H
        ld.ellipse([x - r, y - r, x + r, y + r], fill=(255, 150, 70, a))
    lights = lights.filter(ImageFilter.GaussianBlur(60))
    image = Image.alpha_composite(image.convert("RGBA"), lights)

    bokeh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(bokeh)
    for i in range(26):
        x = (i * 397) % W
        y = 40 + (i * 263) % (H - 80)
        r = 4 + (i * 7) % 11
        bd.ellipse([x - r, y - r, x + r, y + r], fill=(255, 200, 140, 26 + (i * 13) % 30))
    image = Image.alpha_composite(image, bokeh.filter(ImageFilter.GaussianBlur(2.5)))

    vignette = Image.new("L", (W, H), 0)
    vd = ImageDraw.Draw(vignette)
    for i in range(40):
        vd.rectangle([i * 6, i * 4, W - i * 6, H - i * 4], outline=round(150 * (1 - i / 40) ** 2), width=6)
    shade = Image.new("RGBA", (W, H), (5, 4, 10, 255))
    shade.putalpha(vignette.filter(ImageFilter.GaussianBlur(30)))
    return Image.alpha_composite(image, shade)


# --- Nachrichten ---------------------------------------------------------------

@dataclass
class Msg:
    time: str
    parts: list            # (Text, Farbe); Namen in {geschweiften Klammern}
    alpha: float = 1.0
    mention: bool = False
    member: bool = False   # gehört zur Szene
    divider: bool = False
    item: str | None = None
    tag: str | None = None   # Name einer Stelle für Hinweise
    find: str | None = None  # genau diese Textstelle markieren


def name_text(text, hidden):
    return re.sub(r"\{([^}]+)\}", lambda m: NAMES.get(m.group(1), m.group(1)) if hidden else m.group(1), text)


def wrap(draw, parts, width, face=TEXT):
    """Bricht farbige Abschnitte an Wortgrenzen um."""
    lines, line, used = [], [], 0.0
    for text, colour in parts:
        for word in re.findall(r"\S+\s*|\s+", text):
            w = draw.textlength(word, font=face)
            if line and used + draw.textlength(word.rstrip(), font=face) > width:
                lines.append(line)
                line, used = [], 0.0
            line.append((word, colour))
            used += w
    lines.append(line)
    return lines


def draw_parts(draw, x, y, parts, face=TEXT):
    for text, colour in parts:
        draw.text((x, y), text, font=face, fill=colour)
        x += draw.textlength(text, font=face)
    return x


def message_area(messages, size, hidden, scene_bars=0.0, marks=None):
    """Verlauf als eigenes Bild; die neuesten Nachrichten stehen unten. Merkt sich in
    "marks", wo besondere Zeilen stehen."""
    marks = {} if marks is None else marks
    w, h = size
    image = Image.new("RGB", size, CHILD)
    draw = ImageDraw.Draw(image)
    text_x, width = 64, w - 64 - 18

    blocks = []
    for msg in messages:
        if msg.alpha <= 0:
            continue
        parts = [(name_text(t, hidden), c) for t, c in msg.parts]
        lines = [parts] if msg.divider else wrap(draw, parts, width)
        blocks.append((msg, lines, len(lines) * LINE_H + 7))

    # Was oben nicht mehr ganz hineinpasst, ist hinausgescrollt.
    while len(blocks) > 1 and sum(height for *_, height in blocks) > h - 12:
        blocks.pop(0)
    y = h - 10 - sum(height for *_, height in blocks)
    for msg, lines, height in blocks:
        a = ease(msg.alpha)
        if y + height > 0:
            if msg.mention:
                draw.rectangle([4, y - 3, w - 5, y + height - 9], fill=mix(CHILD, (58, 48, 33), a))
                draw.rectangle([4, y - 3, 7, y + height - 9], fill=mix(CHILD, GOLD, a))
                marks["mention"] = (w - 8, y + LINE_H / 2)
            elif msg.member and scene_bars > 0:
                draw.rectangle([4, y - 3, 7, y + height - 9], fill=mix(CHILD, ACCENT, a * scene_bars))
                marks["member"] = (6, y + LINE_H / 2)
            draw.text((16, y + 2), msg.time, font=SMALL, fill=mix(CHILD, MUTED, a))
            if msg.divider:
                text = lines[0][0][0]
                tw = draw.textlength(text, font=SMALL)
                cx = text_x + (width - tw) / 2
                mid = y + LINE_H / 2
                line_colour = mix(CHILD, mix(CHILD, GOLD, 0.45), a)
                draw.line([(text_x, mid), (cx - 12, mid)], fill=line_colour, width=1)
                draw.line([(cx + tw + 12, mid), (text_x + width, mid)], fill=line_colour, width=1)
                draw.text((cx, y + 3), text, font=SMALL, fill=mix(CHILD, GOLD, a))
                marks["divider"] = (cx + tw, y + LINE_H / 2)
            else:
                for number, line in enumerate(lines):
                    faded = [(t, mix(CHILD, c, a)) for t, c in line]
                    draw_parts(draw, text_x, y + number * LINE_H, faded)
                if msg.item:
                    first = "".join(t for t, _ in lines[0])
                    start = text_x + draw.textlength(first[:first.index(msg.item)], font=TEXT)
                    end = start + draw.textlength(msg.item, font=TEXT)
                    draw.line([(start, y + 23), (end, y + 23)], fill=mix(CHILD, LINK, a), width=1)
                    marks["item"] = (start, end, y)
                if msg.tag:
                    marks[msg.tag] = (text_x + draw.textlength("".join(t for t, _ in lines[0]), font=TEXT),
                                      y + LINE_H / 2)
                    for number, line in enumerate(lines):
                        joined = "".join(t for t, _ in line)
                        found = name_text(msg.find, hidden) if msg.find else None
                        if found and found in joined:
                            start = text_x + draw.textlength(joined[:joined.index(found)], font=TEXT)
                            end = start + draw.textlength(found, font=TEXT)
                            top_y = y + number * LINE_H
                            draw.rounded_rectangle([start - 4, top_y + 1, end + 4, top_y + LINE_H - 1], radius=6,
                                                   outline=GOLD, width=2)
                            marks[msg.tag] = (text_x + draw.textlength(joined.rstrip(), font=TEXT) + 8,
                                              top_y + LINE_H / 2)
                            break
        y += height
    return image


# --- Zustand eines Bildes ------------------------------------------------------

@dataclass
class State:
    tab: str = "RP"
    rp: list = field(default_factory=list)
    all: list = field(default_factory=list)
    snooper: float = 0.0
    snooped: list = field(default_factory=list)
    scene_icon: float = 0.0
    scene: float = 0.0
    names: float = 0.0
    tell_tab: float = 0.0
    tells: list = field(default_factory=list)
    tooltip: float = 0.0
    writer: float = 0.0
    typed: str = ""
    cursor: bool = False
    menu: float = 0.0
    menu_hover: bool = False
    pointer: tuple | None = None
    press: float = 0.0
    feature: int = 0
    feature_in: float = 1.0
    done: int = 0


FEATURES = [
    ("RP colours", "Emotes in orange, speech in white, *actions* marked \u2013 even while you type."),
    ("Mentions", "Messages that name you stand out, with an optional sound."),
    ("Item tooltips", "Hover a linked item to see what it is."),
    ("Long messages", "Up to 10,000 characters, split at sentence ends, shown as one block."),
    ("Snooper", "Docked above the chat: only what your target says and does."),
    ("Scenes", "Mark your roleplay partners and hide everyone else nearby."),
    ("Party history", "Dividers for new parties and duties, and a coloured battle log."),
    ("Hidden names", "Stand-in names for screenshots, switched with one click."),
    ("Tells in tabs", "Each conversation opens in its own tab."),
]


def tab_strip(image, state, left, top, right):
    draw = ImageDraw.Draw(image)
    x = left + 14
    tabs = ["RP", "All", "Party", "Community"]
    spots = {}
    for name in tabs:
        w = draw.textlength(name, font=BOLD) + 22
        active = name == state.tab
        if active:
            paste_panel(image, x, top + 10, w, 30, 6, (52, 36, 32))
            draw = ImageDraw.Draw(image)
            draw.rectangle([x + 9, top + 37, x + w - 9, top + 39], fill=ACCENT)
        draw.text((x + 11, top + 13), name, font=BOLD, fill=SPEECH if active else MUTED)
        spots[name] = (x + w / 2, top + 25)
        x += w + 4
    if state.tell_tab > 0:
        a = ease(state.tell_tab)
        draw.line([(x + 6, top + 16), (x + 6, top + 34)], fill=mix(WINDOW, MUTED, a), width=1)
        x += 16
        label = "Person B" if state.names > 0.5 else "Cira"
        active = state.tab == "Cira"
        w = draw.textlength(label, font=BOLD) + (22 if active else 36)
        if active:
            paste_panel(image, x, top + 10, w, 30, 6, (52, 36, 42))
            draw = ImageDraw.Draw(image)
            draw.rectangle([x + 9, top + 37, x + w - 9, top + 39], fill=TELL)
        draw.text((x + 11, top + 13), label, font=BOLD, fill=mix(WINDOW, TELL, a))
        if not active:
            draw.ellipse([x + w - 15, top + 22, x + w - 8, top + 29], fill=mix(WINDOW, TELL, a))
        spots["Cira"] = (x + w / 2, top + 25)

    # Rechts: Szene, verborgene Namen, Snooper, Einstellungen.
    icons = []
    if state.scene_icon > 0:
        icons.append(("eye", state.scene > 0.5, state.scene_icon))
    if state.names > 0:
        icons.append(("mask", True, state.names))
    icons += [("binoculars", state.snooper > 0.5, 1.0), ("gear", False, 1.0)]
    x = right - 14 - len(icons) * 36 + 4
    for kind, on, a in icons:
        if on:
            paste_panel(image, x, top + 10, 32, 32, 6, mix(WINDOW, (74, 44, 30), a))
        colour = mix(WINDOW, GOLD if on else MUTED, a)
        image.alpha_composite(icon(kind, colour, 20), (round(x + 6), round(top + 16)))
        spots[kind] = (x + 16, top + 26)
        x += 36
    return spots


def chat_window(image, state):
    left, top, right, bottom = CHAT
    w, h = right - left, bottom - top
    paste_panel(image, left, top, w, h, 10, WINDOW, BORDER, shadow=16, alpha=246)
    spots = tab_strip(image, state, left, top, right)
    draw = ImageDraw.Draw(image)
    draw.line([(left + 12, top + 50), (right - 12, top + 50)], fill=BORDER, width=1)

    area = (w - 24, h - 58 - 56)
    hidden = state.names >= 1
    marks = {}
    messages = {"RP": state.rp, "Cira": state.tells}.get(state.tab, state.all)
    area_image = message_area(messages, area, hidden, state.scene, marks)
    if 0 < state.names < 1:
        other = message_area(messages, area, True, state.scene)
        area_image = Image.blend(area_image, other, ease(state.names))
    rounded = panel(area[0], area[1], 8, (255, 255, 255))[0].getchannel("A")
    image.paste(area_image, (left + 12, top + 58), rounded)

    # Eingabezeile.
    y = bottom - 46
    paste_panel(image, left + 12, y, 78, 34, 7, BUTTON)
    paste_panel(image, left + 98, y, w - 110, 34, 7, FRAME)
    draw = ImageDraw.Draw(image)
    chip, chip_colour = ("Tell", TELL) if state.tab == "Cira" else ("Say", SPEECH)
    draw.text((left + 51 - draw.textlength(chip, font=SMALL) / 2, y + 6), chip, font=SMALL, fill=chip_colour)
    draw.text((left + 112, y + 5), "Write a message \u2026", font=TEXT, fill=MUTED)
    for key, value in marks.items():
        if key == "item":
            start, end, iy = value
            spots["item"] = (left + 12 + (start + end) / 2, top + 58 + iy + 12)
        else:
            spots[key] = (left + 12 + value[0], top + 58 + value[1])
    return spots


def snooper(image, state):
    if state.snooper <= 0:
        return {}
    a = ease(state.snooper)
    left, top, right, _ = CHAT
    w = right - left
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    y = top - SNOOP_H + round((1 - a) * 30)
    paste_panel(layer, left, y, w, SNOOP_H, 10, WINDOW, BORDER, shadow=12, alpha=246)
    d = ImageDraw.Draw(layer)
    layer.alpha_composite(icon("binoculars", MUTED, 18), (left + 16, y + 14))
    name = name_text("{Bo Berg}", state.names > 0.5)
    d.text((left + 44, y + 10), name, font=HEAD, fill=GOLD)
    spots = {"snooper": (left + 50 + d.textlength(name, font=HEAD), y + 22)}
    layer.alpha_composite(icon("pin", MUTED, 18), (right - 64, y + 14))
    layer.alpha_composite(icon("close", MUTED, 18), (right - 34, y + 14))
    area = (w - 24, SNOOP_H - 56)
    content = message_area(state.snooped, area, state.names > 0.5)
    rounded = panel(area[0], area[1], 8, (255, 255, 255))[0].getchannel("A")
    content = content.convert("RGBA")
    content.putalpha(rounded)
    layer.alpha_composite(content, (left + 12, y + 44))
    fade(layer, a)
    image.alpha_composite(layer)
    return spots


def fade(layer, strength):
    if strength < 1:
        layer.putalpha(layer.getchannel("A").point(lambda v: round(v * strength)))


def tooltip(image, state, at):
    if state.tooltip <= 0:
        return
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x = min(max(at[0] - 160, CHAT[0] + 12), CHAT[2] - 342)
    y = at[1] - 170
    paste_panel(layer, x, y, 330, 146, 9, POPUP, BORDER, shadow=12)
    d = ImageDraw.Draw(layer)
    paste_panel(layer, x + 14, y + 14, 46, 46, 7, (74, 55, 38))
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle([x + 25, y + 24, x + 44, y + 52], radius=4, fill=(176, 134, 82))
    d.arc([x + 36, y + 29, x + 54, y + 47], 270, 90, fill=(176, 134, 82), width=4)
    d.text((x + 72, y + 12), "Weathered Tankard", font=BOLD, fill=LINK)
    d.text((x + 72, y + 36), "Miscellany", font=SMALL, fill=MUTED)
    d.line([(x + 14, y + 74), (x + 316, y + 74)], fill=BORDER)
    d.text((x + 14, y + 84), "Smells faintly of honey and of", font=SMALL, fill=SPEECH)
    d.text((x + 14, y + 108), "many long evenings.", font=SMALL, fill=SPEECH)
    fade(layer, ease(state.tooltip))
    image.alpha_composite(layer)
    return {"tooltip": (x + 330, y + 30)}


def coloured(text):
    """Wie im Plugin: Im Emote ist die Rede weiß, alles andere orange."""
    parts, speaking, start = [], False, 0
    for index, char in enumerate(text):
        if char == '"':
            if speaking:
                parts.append((text[start:index + 1], SPEECH))
                start = index + 1
            else:
                parts.append((text[start:index], EMOTE))
                start = index
            speaking = not speaking
    parts.append((text[start:], SPEECH if speaking else EMOTE))
    return [(piece, colour) for piece, colour in parts if piece]


def writer(image, state):
    if state.writer <= 0:
        return {}
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rise = round((1 - ease(state.writer)) * 20)
    left, top, right, bottom = CHAT[0] + 70, CHAT[1] - 38 + rise, CHAT[2] - 20, CHAT[1] + 182 + rise
    paste_panel(layer, left, top, right - left, bottom - top, 11, (26, 24, 38), (130, 110, 74), shadow=18)
    d = ImageDraw.Draw(layer)
    d.text((left + 18, top + 11), "Emote", font=HEAD, fill=EMOTE)
    typed = re.sub(r"[{}]", "", state.typed)
    parts = max(1, math.ceil(len(typed) / 240))
    counter = f"{len(typed)}/10000" + (f" ({parts} msgs)" if parts > 1 else "")
    d.text((right - 54 - d.textlength(counter, font=SMALL), top + 14), counter, font=SMALL, fill=MUTED)
    spots = {"counter": (right - 54 - d.textlength(counter, font=SMALL) / 2, top + 1)}
    paste_panel(layer, right - 40, top + 10, 28, 28, 6, BUTTON)
    layer.alpha_composite(icon("close", SPEECH, 16), (right - 34, top + 16))
    paste_panel(layer, left + 14, top + 48, right - left - 28, bottom - top - 62, 8, FRAME)
    d = ImageDraw.Draw(layer)
    lines = wrap(d, coloured(typed), right - left - 60) if typed else [[]]
    y = top + 56
    end = left + 26
    for line in lines[-5:]:
        # Hinweis ans Ende der ersten Zeile mit Rede, damit die Linie keinen Text kreuzt.
        if "speech" not in spots and any(colour == SPEECH and text.strip() for text, colour in line):
            width = d.textlength("".join(text for text, _ in line).rstrip(), font=TEXT)
            spots["speech"] = (left + 26 + width + 8, y + 14)
        end = draw_parts(d, left + 26, y, line)
        y += 28
    if state.cursor:
        d.line([(end + 2, y - 24), (end + 2, y - 5)], fill=SPEECH, width=2)
    fade(layer, ease(state.writer))
    image.alpha_composite(layer)
    return spots


def options_menu(image, state, at):
    if state.menu <= 0:
        return
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x, y = at
    entries = ["Edit tab \u201cRP\u201d", "New tab", None, "End scene", "Hide names (screenshot)", "Clear chat",
               "Close window"]
    paste_panel(layer, x, y, 270, 218, 8, POPUP, BORDER, shadow=12)
    d = ImageDraw.Draw(layer)
    yy = y + 10
    for entry in entries:
        if entry is None:
            d.line([(x + 10, yy + 4), (x + 260, yy + 4)], fill=BORDER)
            yy += 10
            continue
        if entry.startswith("Hide") and state.menu_hover:
            paste_panel(layer, x + 6, yy - 2, 258, 30, 5, (110, 60, 34))
            d = ImageDraw.Draw(layer)
        d.text((x + 16, yy + 1), entry, font=SMALL, fill=SPEECH)
        yy += 32
    fade(layer, ease(state.menu))
    image.alpha_composite(layer)


def feature_list(image, state):
    d = ImageDraw.Draw(image)
    # Mit dem größten Feld gerechnet, damit die Liste beim Wechsel nicht springt.
    y = round((H - 60 - (36 * (len(FEATURES) - 1) + 96)) / 2) + 6
    for index, (title, text) in enumerate(FEATURES):
        current = index == state.feature
        if current:
            a = ease(state.feature_in)
            lines = wrap(d, [(text, SPEECH)], 360, ITEM_TEXT)[:2]
            box = 48 + 24 * len(lines)
            paste_panel(image, LIST_X - 14, y - 8, 412, box, 10, (36, 30, 40), mix((36, 30, 40), GOLD, 0.35 * a),
                        alpha=round(200 * a))
            d = ImageDraw.Draw(image)
            image.alpha_composite(icon("diamond", mix(MUTED, ACCENT, a), 16), (LIST_X, y + 6))
            d.text((LIST_X + 28, y), title, font=ITEM_TITLE, fill=mix(MUTED, GOLD, a))
            for number, line in enumerate(lines):
                draw_parts(d, LIST_X + 28, y + 32 + number * 24,
                           [(t, mix((36, 30, 40), (226, 222, 232), a)) for t, _ in line], ITEM_TEXT)
            y += box
        else:
            done = index < state.done
            image.alpha_composite(icon("check" if done else "dot", GOLD if done else MUTED, 16), (LIST_X, y + 5))
            d.text((LIST_X + 28, y), title, font=ITEM_NAME, fill=(214, 208, 220) if done else MUTED)
            y += 36
    d.text((LIST_X, H - 52), "English \u00b7 Deutsch \u00b7 Fran\u00e7ais \u00b7 \u65e5\u672c\u8a9e",
           font=font("YuGothM.ttc", 17), fill=MUTED)


def note(image, text, at, anchor):
    """Hinweis: Schild mit Text, feine Linie zur gemeinten Stelle (glatt gezeichnet)."""
    probe = ImageDraw.Draw(image)
    w = probe.textlength(text, font=NOTE) + 26
    x, y = at
    big = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    ax, ay = anchor
    d.line([(x * SS, (y + 17) * SS), (ax * SS, ay * SS)], fill=GOLD + (170,), width=2 * SS)
    d.ellipse([(ax - 5) * SS, (ay - 5) * SS, (ax + 5) * SS, (ay + 5) * SS], fill=GOLD + (255,),
              outline=(12, 11, 18, 255), width=2 * SS)
    image.alpha_composite(big.resize((W, H), Image.LANCZOS))
    paste_panel(image, x, y, w, 34, 17, (30, 26, 40), mix((30, 26, 40), GOLD, 0.7), shadow=8)
    ImageDraw.Draw(image).text((x + 13, y + 6), text, font=NOTE, fill=PARCHMENT)


def render(state, show_list=True, notes=None):
    image = backdrop(W, H).copy()
    if show_list:
        feature_list(image, state)
    spots = snooper(image, state)
    spots.update(chat_window(image, state))
    if "item" in spots:
        spots.update(tooltip(image, state, spots["item"]) or {})
    spots.update(writer(image, state))
    options_menu(image, state, (CHAT[0] + 30, CHAT[1] + 46))
    if state.pointer is not None:
        x, y = state.pointer
        if state.press > 0:
            ring = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            r = 8 + 16 * state.press
            ImageDraw.Draw(ring).ellipse([x - r, y - r, x + r, y + r], outline=GOLD + (round(200 * (1 - state.press)),),
                                         width=3)
            image.alpha_composite(ring)
        image.alpha_composite(icon("pointer", SPEECH, 28), (round(x) - 3, round(y) - 1))
    for text, at, key, *offset in (notes or []):
        dx, dy = offset[0] if offset else (0, 0)
        note(image, text, at, (spots[key][0] + dx, spots[key][1] + dy))
    return image.convert("RGB"), spots


# --- Ablauf --------------------------------------------------------------------

RP_HISTORY = [
    Msg("20:14", [("{Aria Wind} leans against the counter. ", EMOTE), ('"A mead, please."', SPEECH)]),
    Msg("20:14", [("{Bo Berg}: Coming right up! ", SPEECH), ("*reaches for the jug*", EMOTE)], member=True),
    Msg("20:15", [("{Dex Rowe} shouts: Fresh fish! Best prices in town!", SHOUT)]),
    Msg("20:15", [("{Bo Berg}: Found this behind the bar: ", SPEECH), ("Weathered Tankard", LINK)], member=True,
        item="Weathered Tankard"),
    Msg("20:16", [("{Cira Moss}: Aria, save me a seat! ", SPEECH), ("<waves>", EMOTE)], mention=True, member=True),
]

EMOTE_TEXT = ('raises the mug and looks around the crowded room. "To old friends, and to the ones we have yet '
              'to meet!" Then she turns towards the door and pulls out a chair. "Come on, {Cira}, sit with us. '
              'There is still room by the fire, and {Bo} is paying tonight." She laughs softly and sets the mug down.')

BO_POUR = Msg("20:17", [("{Bo Berg} slides two mugs across the counter. ", EMOTE),
                        ('"On the house \u2013 just this once."', SPEECH)], member=True)

ALL_EXTRA = [
    Msg("21:02", [("New duty: The Sunken Vault \u00b7 New party", GOLD)], divider=True),
    Msg("21:02", [("{Cira Moss}: Ready when you are!", PARTY)]),
    Msg("21:03", [("You use Ember Lance.", ACTION)]),
    Msg("21:03", [("The Stone Warden takes 12,480 damage.", DAMAGE)]),
    Msg("21:03", [("{Cira Moss} recovers 6,210 HP.", HEAL)]),
    Msg("21:03", [("You gain the effect of Quickening.", BUFF)]),
]


def timeline():
    """Liefert (Zustand, Dauer in Millisekunden)."""
    s = State()

    def snapshot():
        # Nachrichten werden später weiter verändert; jedes Bild braucht seinen Stand.
        return replace(s, rp=[replace(m) for m in s.rp], all=[replace(m) for m in s.all],
                       snooped=[replace(m) for m in s.snooped], tells=[replace(m) for m in s.tells])

    def hold(ms):
        return [(snapshot(), ms)]

    def tween(steps, apply):
        out = []
        for step in range(1, steps + 1):
            apply(ease(step / steps), step / steps)
            out.append((snapshot(), STEP))
        return out

    def move(target, steps=18):
        start = s.pointer or (CHAT[2] + 40, CHAT[3] - 40)

        def apply(t, _):
            s.pointer = (start[0] + (target[0] - start[0]) * t, start[1] + (target[1] - start[1]) * t)
        return tween(steps, apply)

    def click():
        def apply(t, _):
            s.press = t
        frames = tween(8, apply)
        s.press = 0
        return frames

    def feature(index):
        s.done = index
        s.feature = index

        def apply(t, _):
            s.feature_in = t
        return tween(8, apply)

    def arrive(lst, msg, steps=8):
        msg = replace(msg, alpha=0.0)
        lst.append(msg)

        def apply(t, _):
            msg.alpha = t
        return tween(steps, apply)

    frames = []
    s.feature_in = 0
    frames += feature(0)
    frames += hold(300)
    for msg in RP_HISTORY[:4]:
        frames += arrive(s.rp, msg)
        frames += hold(650)
    frames += feature(1)
    frames += arrive(s.rp, RP_HISTORY[4])
    frames += hold(1900)

    # Gegenstand: Maus darauf, Tooltip.
    frames += feature(2)
    _, spots = render(s)
    frames += move(spots["item"], 22)

    def show_tip(t, _):
        s.tooltip = t
    frames += tween(8, show_tip)
    frames += hold(1900)

    def hide_tip(t, _):
        s.tooltip = 1 - t
    frames += tween(6, hide_tip)

    # Lange Nachricht im Schreibfenster.
    frames += feature(3)
    frames += move((CHAT[0] + 300, CHAT[3] - 30), 14)
    s.pointer = None

    def open_writer(t, _):
        s.writer = t
    frames += tween(9, open_writer)
    s.cursor = True
    for length in range(5, len(EMOTE_TEXT) + 5, 5):
        s.typed = EMOTE_TEXT[:length]
        frames += hold(STEP)
    for blink in range(4):
        s.cursor = blink % 2 == 1
        frames += hold(300)

    def close_writer(t, _):
        s.writer = 1 - t
    frames += tween(7, close_writer)
    s.typed = ""
    frames += arrive(s.rp, Msg("20:16", coloured("{Aria Wind} " + EMOTE_TEXT)), 10)
    frames += hold(2400)

    # Snooper: Fernglas anklicken.
    frames += feature(4)
    _, spots = render(s)
    frames += move(spots["binoculars"], 20)
    frames += click()
    s.snooped = [replace(RP_HISTORY[1]), replace(RP_HISTORY[3])]

    def open_snooper(t, _):
        s.snooper = t
    frames += tween(10, open_snooper)
    frames += hold(900)
    pour = replace(BO_POUR, alpha=0.0)
    snooped = replace(BO_POUR, alpha=0.0)
    s.rp.append(pour)
    s.snooped.append(snooped)

    def arrive_both(t, _):
        pour.alpha = t
        snooped.alpha = t
    frames += tween(8, arrive_both)
    frames += hold(2300)

    # Szene: Auge an, Fremde verschwinden.
    frames += feature(5)

    def show_eye(t, _):
        s.scene_icon = t
    frames += tween(6, show_eye)
    _, spots = render(s)
    frames += move(spots["eye"], 16)
    frames += click()
    dex = next(m for m in s.rp if "Dex" in m.parts[0][0])

    def scene_on(t, _):
        s.scene = t
        dex.alpha = 1 - t
    frames += tween(10, scene_on)
    frames += hold(2300)

    # Gruppenverlauf: Tab "All".
    frames += feature(6)
    _, spots = render(s)
    frames += move(spots["All"], 18)
    frames += click()
    s.tab = "All"
    s.all = [replace(m) for m in s.rp[-3:]]
    frames += hold(400)
    for msg in ALL_EXTRA:
        frames += arrive(s.all, msg, 6)
        frames += hold(260)
    frames += hold(2200)

    # Namen verbergen über das Optionsmenü.
    frames += feature(7)
    _, spots = render(s)
    frames += move(spots["RP"], 16)
    frames += click()
    s.tab = "RP"

    def open_menu(t, _):
        s.menu = t
    frames += tween(6, open_menu)
    frames += move((CHAT[0] + 140, CHAT[1] + 46 + 120), 12)
    s.menu_hover = True
    frames += hold(500)
    frames += click()

    def names_on(t, _):
        s.menu = 1 - t
        s.names = t
    frames += tween(12, names_on)
    s.menu_hover = False
    frames += hold(2400)

    # Flüstern bekommt einen eigenen Tab.
    frames += feature(8)

    def names_off(t, _):
        s.names = 1 - t
    frames += tween(10, names_off)

    def tell_in(t, _):
        s.tell_tab = t
    frames += tween(8, tell_in)
    frames += hold(700)
    _, spots = render(s)
    frames += move(spots["Cira"], 18)
    frames += click()
    s.tab = "Cira"
    s.tells = [Msg("20:18", [("{Cira Moss} >> Thank you for the mead! Same table tomorrow?", TELL)])]
    frames += hold(900)
    frames += arrive(s.tells, Msg("20:18", [(">> {Cira Moss}: Always. Sleep well!", TELL)]))
    frames += hold(1600)
    s.done = len(FEATURES)
    s.feature = -1
    frames += hold(2200)
    return frames


def still(name, size, chat, state, notes, pointer_at=None):
    """Standbild für einen Abschnitt der README."""
    stage(size, chat)
    if pointer_at:
        _, spots = render(state, show_list=False)
        state = replace(state, pointer=spots[pointer_at])
    image, _ = render(state, show_list=False, notes=notes)
    path = OUTPUT / f"feature-{name}.webp"
    image.save(path, quality=92, method=6)
    print(f"{path.name}: {path.stat().st_size / 1024:.0f} KB")
    return image


def stills():
    history = [replace(m) for m in RP_HISTORY]
    block = Msg("20:16", coloured("{Aria Wind} " + EMOTE_TEXT), tag="intext", find="{Cira}")

    still("writing", (1060, 470), (40, 130, 640, 450),
          State(rp=[history[1], history[3]], writer=1, typed=EMOTE_TEXT, cursor=True),
          [("Up to 10,000 characters, sent in parts", (680, 40), "counter"),
           ("Coloured as you type", (680, 176), "speech")])

    still("chat", (1060, 470), (40, 110, 640, 440),
          State(rp=history, tell_tab=1, tooltip=1),
          [("Your own tabs", (680, 20), "Party", (0, -14)),
           ("Each tell gets its own tab", (680, 66), "Cira", (0, -14)),
           ("Item details on hover", (680, 214), "tooltip"),
           ("Messages that name you stand out", (680, 372), "mention")],
          pointer_at="item")

    scene = [history[0], history[1], replace(history[2], alpha=0), history[3], history[4],
             replace(BO_POUR, tag="partner")]
    still("scenes", (1060, 600), (40, 250, 640, 580),
          State(rp=scene, snooped=[history[1], history[3], replace(BO_POUR)], snooper=1, scene_icon=1, scene=1),
          [("Snooper: only your target", (680, 20), "snooper"),
           ("Everyone else in public chat is hidden", (680, 216), "eye"),
           ("Your scene partners are marked", (680, 510), "partner")])

    party = [replace(m) for m in ALL_EXTRA]
    party[3] = replace(party[3], tag="damage")
    still("party", (1060, 460), (40, 100, 640, 430),
          State(tab="All", all=party),
          [("A line for each new duty and party", (680, 130), "divider"),
           ("Battle log in colour", (680, 300), "damage")])

    still("names", (1060, 630), (40, 230, 640, 600),
          State(rp=[block, replace(BO_POUR)],
                snooped=[history[1], history[3], replace(BO_POUR)], snooper=1, names=1),
          [("Also in the snooper", (680, 14), "snooper"),
           ("One click hides every name", (680, 196), "mask"),
           ("Even inside the text", (680, 430), "intext")])


def save(path, frames, durations, quality):
    # Selten ganze Bilder: Meist ändert sich nur ein kleiner Teil, das spart viel Platz.
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=durations,
                   loop=0, quality=quality, method=6, kmin=150, kmax=200)
    print(f"{path.name}: {len(frames)} Bilder, {path.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    OUTPUT.mkdir(exist_ok=True)
    stills()
    stage((1200, 720), (40, 338, 710, 686))
    states = timeline()
    images, durations = [], []
    for state, duration in states:
        image, _ = render(state)
        # Gleiche Bilder hintereinander zusammenfassen.
        if images and duration and image.tobytes() == images[-1].tobytes():
            durations[-1] += duration
            continue
        images.append(image)
        durations.append(duration)
    first = images[0]
    last = images[-1]
    for step in range(1, 13):
        images.append(Image.blend(last, first, ease(step / 12)))
        durations.append(STEP)
    print(f"{sum(durations) / 1000:.1f} s")
    if "--frames" in sys.argv:
        # Die länger stehenden Bilder zum Ansehen ablegen.
        check = Path(sys.argv[sys.argv.index("--frames") + 1])
        check.mkdir(parents=True, exist_ok=True)
        for index, (image, duration) in enumerate(zip(images, durations)):
            if duration >= 900:
                image.save(check / f"{index:03d}.png")
    save(OUTPUT / "chat-en-4.webp", images, durations, 82)
