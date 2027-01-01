"""Musik, Geräusche und Stimme des Films (siehe ../make_film.py).

Die Musik ist eine eigens geschriebene Jig im Sechsachteltakt: zwei Schläge und damit eine Sekunde je
Takt, D-dorisch, zum Schluss in D-Dur. Die Instrumente spielt fluidsynth mit einem freien Soundfont
(MuseScore_General oder FluidR3, beide MIT), jedes in eine eigene Spur; gemischt wird hier. Welche
Geräusche wann kommen, meldet der Film (cue() in film.js).

Benötigt NumPy, fluidsynth und ffmpeg.
"""

import re
import struct
import subprocess
import sys
import tempfile
import wave
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import make_soundtrack as old  # noqa: E402
from make_soundtrack import RATE, Mix, band, chime, drum, hiss, room, seconds, soften, sweep, tap  # noqa: E402

FONTS = ("/usr/share/sounds/sf3/MuseScore_General_Full.sf3", "/usr/share/sounds/sf3/MuseScore_General.sf3", "/usr/share/sounds/sf2/FluidR3_GM.sf2")
EIGHTH = 1 / 6          # Sekunden
VOICE = 0.2             # so lange nach Beginn der Szene spricht die Stimme (VOICE in plan.js)

rng = np.random.default_rng(23)

# --- Noten --------------------------------------------------------------------------

CHORDS = {   # Basston und Töne der Begleitung
    "Dm": (38, (50, 57, 62, 65, 69)), "Bb": (34, (53, 58, 62, 65, 70)), "F": (41, (53, 57, 60, 65, 69)), "C": (36, (52, 55, 60, 64, 67)),
    "Gm": (43, (50, 55, 62, 67, 70)), "G": (43, (50, 55, 59, 62, 67)), "A": (33, (52, 57, 61, 64, 69)), "D": (38, (50, 57, 62, 66, 69)),
    "Bm": (35, (54, 59, 62, 66, 71)), "Asus": (33, (52, 57, 62, 64, 69)),
}

# Je Szene ihre Takte: Akkord und Melodie; eine Zahl hinter dem Ton ist seine Länge in Achteln, r eine Pause.
TUNE = {
    "logo": ["Dm d5:2 a5 a5:2 g5", "F f5:2 g5 a5:3", "C g5:2 e5 c5:2 e5", "G d5 e5 d5 b4:3", "Dm d5:5 r"],
    "write": ["Dm a4:3 d5:3", "Bb f5:3 d5:3", "F c5:2 d5 f5:2 g5", "C e5:4 c5 d5", "Bb d5:2 f5 bb5:2 a5", "F c6:2 a5 f5:2 a5", "C g5:2 e5 g5:3"],
    "tells": ["Dm d5:2 a5 a5:2 g5", "F f5:2 g5 a5:2 c6", "Bb d6:2 c6 bb5:2 f5", "F a5:2 g5 f5:2 c5", "C g5 a5 g5 e5:3"],
    "messenger": ["Bb d6 r bb5 f5:2 r", "F c6 r a5 f5:2 r", "Gm bb5:2 a5 g5:2 d5", "C e5 f5 g5 c6:3"],
    "snooper": ["Dm d4 r f4 e4 r c#4", "Dm d4 r g#4 a4:2 r", "Dm d5:2 a5 a5:2 g5", "F f5:2 g5 a5:3", "C g5:2 e5 c5:2 e5", "A e5 f5 e5 c#5:3"],
    "range": ["Bb d6:2 c6 bb5:2 f5", "C e6:2 d6 c6:2 g5", "F a5:3 c6:3", "Dm a5:4 f5 g5", "C g5:3 e5:3"],
    "people": ["F c6:2 a5 f5:2 a5", "C g5:2 a5 g5 e5 c5", "Bb d5:2 f5 bb5:2 a5", "C g5:2 a5 bb5 c6 e6"],
    "names": ["Dm d5 a5 f5 d6 a5 f5", "Bb d5 bb5 f5 d6 bb5 f5", "Gm g5 d6 bb5 g6 d6 bb5", "A e5 a5 c#6 e6:2 r", "Dm d5:2 a5 a5:2 g5"],
    "adverts": ["Dm a5 g#5 a5 f5:2 d5", "G b5 a#5 b5 g5:2 d5", "C c6:2 g5 e5:3"],
    "commands": ["F f5:2 a5 c6:2 a5", "Bb bb5:2 d6 f6:2 d6", "C e6:2 c6 g5:3"],
    "save": ["Dm d6:3 a5:3", "Bb f5:2 g5 a5:2 bb5", "F c6:4 a5:2"],
    "look": ["Gm bb5:2 a5 g5:2 d5", "C e5:2 g5 c6:2 bb5", "F a5:2 c6 f6:2 d6", "A e6:2 c#6 a5 b5 c#6"],
    "end": ["D d5:2 a5 a5:2 g5", "Bm f#5:2 g5 a5:3", "G b5:2 d6 b5:2 g5", "Asus a5:2 g5 f#5:2 e5", "A a5 b5 c#6 e6:3", "D d6:10 r:2"],
}

# Spuren: Programm (General MIDI), Lautstärke im Mix in dB, Platz im Stereobild, Hallanteil, tiefste Frequenz.
STEMS = {
    "fiddle": (40, -19.5, -.22, .34, 180), "whistle": (72, -23.5, .25, .5, 400), "flute": (73, -21, .15, .5, 220), "recorder": (74, -22, .3, .45, 250),
    "harp": (46, -22, -.45, .45, 90), "guitar": (25, -22.5, .45, .2, 120), "dulcimer": (15, -24, -.5, .35, 150), "accordion": (21, -25, .5, .25, 180),
    "strings": (48, -22.5, 0, .45, 120), "cello": (42, -22, -.3, .4, 60), "horns": (60, -23, .35, .5, 90), "choir": (52, -25, 0, .6, 150),
    "pizz": (45, -20.5, .1, .35, 50), "bass": (32, -20, 0, .05, 35), "bassoon": (70, -20.5, -.1, .35, 60), "clarinet": (71, -22.5, .15, .4, 120),
    "celesta": (8, -21.5, .2, .55, 200), "bells": (9, -26, .35, .55, 400), "xylophone": (13, -23, -.25, .35, 200), "tuba": (58, -21, .05, .2, 40),
    "timpani": (47, -19, -.1, .5, 40), "taiko": (116, -19, 0, .35, 35), "kit": (None, -23, .2, .25, 120),
}

# Wer in welcher Szene spielt: Melodie (Spur, Versetzung in Halbtönen, Stärke) und Begleitung mit Stärke.
SCORE = {
    "logo": dict(lead=[("fiddle", 0, 1), ("whistle", 12, .8), ("recorder", 0, .7)], strings=.9, horns=.8, guitar=.9, harp=.7, bass=1, beat=1, shake=1, tambourine=.9),
    "write": dict(lead=[("flute", 0, .8)], strings=.55, harp=.9, guitar=.45, bass=.7, beat=.45, shake=.4, cello=.7),
    "tells": dict(lead=[("fiddle", 0, .9), ("recorder", 0, .5)], strings=.55, guitar=.9, dulcimer=.6, bass=1, beat=.9, shake=.9, clap=.7),
    "messenger": dict(lead=[("pizz", 0, 1), ("bells", 12, .8), ("recorder", 0, .5)], strings=.4, harp=.8, guitar=.7, bass=.9, beat=.7, shake=.8, clap=.8),
    "snooper": dict(lead=[("fiddle", 0, .9), ("clarinet", 0, .7)], strings=.5, guitar=.85, dulcimer=.7, bass=1, beat=.9, shake=.9, tambourine=.6),
    "range": dict(lead=[("fiddle", 0, .9), ("whistle", 0, .8), ("flute", 0, .9)], strings=.6, harp=.8, guitar=.9, accordion=.7, bass=1, beat=1, shake=1, tambourine=.9, clap=.8),
    "people": dict(lead=[("accordion", 0, 1), ("fiddle", 0, .8)], strings=.6, guitar=.9, horns=.6, bass=1, beat=1, shake=.9, tambourine=1, clap=.9),
    "names": dict(lead=[("celesta", 0, 1)], choir=.9, strings=.5, harp=.5, bass=.7, beat=.5, shake=.5),
    "adverts": dict(lead=[("xylophone", 0, 1), ("clarinet", -12, .7)], guitar=.6, tuba=1, beat=.8, shake=.7, tambourine=.7),
    "commands": dict(lead=[("fiddle", 0, .8), ("bells", 0, .7)], strings=.5, guitar=.9, dulcimer=.7, harp=.6, bass=1, beat=.9, shake=.9, clap=.8),
    "save": dict(lead=[("flute", 0, .9), ("cello", -24, .8)], strings=.8, harp=.9, guitar=.5, horns=.5, bass=.8, beat=.55, shake=.5),
    "look": dict(lead=[("fiddle", 0, .9), ("recorder", 0, .7)], strings=.8, guitar=.9, harp=.6, horns=.5, bass=1, beat=.95, shake=1, tambourine=.7, clap=.7),
    "end": dict(lead=[("fiddle", 0, 1), ("whistle", 12, .9), ("flute", 0, .8)], strings=1, horns=1, choir=.8, harp=.9, guitar=1, dulcimer=.6, bass=1, beat=1.05, shake=1, tambourine=1, clap=.9),
}

NAMES = {"c": 0, "d": 2, "e": 4, "f": 5, "g": 7, "a": 9, "b": 11}


def read(tokens):
    """Liest eine Melodiezeile: Ton (oder None), Beginn und Länge in Achteln."""
    at, notes = 0, []
    for token in tokens:
        name, _, length = token.partition(":")
        length = int(length or 1)
        match = re.fullmatch(r"([a-g])([#b]?)(\d)", name)
        note = None if name == "r" else NAMES[match[1]] + {"#": 1, "b": -1, "": 0}[match[2]] + 12 * (int(match[3]) + 1)
        notes.append((note, at, length))
        at += length
    return notes


class Band:
    """Sammelt je Spur Töne: Beginn und Länge in Sekunden, Anschlag von 0 bis 1."""

    def __init__(self):
        self.notes = {name: [] for name in STEMS}
        self.swell = {name: [] for name in STEMS}

    def play(self, stem, note, at, length, power, loose=.006):
        at = max(0, at + rng.normal(0, loose))
        self.notes[stem].append((at, at + max(.03, length), int(note), int(np.clip(round(127 * power * rng.uniform(.94, 1.06)), 8, 127))))

    def bend(self, stem, at, value):
        """Ausdruck (Lautstärke während des Tons), 0 bis 1."""
        self.swell[stem].append((at, int(127 * value)))


def compose(scenes):
    """Setzt alle Stimmen. Gibt die Töne und die Schläge des Schlagwerks zurück."""
    play, hits = Band(), []
    start = {scene["name"]: scene["start"] / 1000 for scene in scenes}

    # Auftakt: nervöses Zupfen, das am Limit abreißt, dann purzeln die Töne mit den Buchstaben hinunter.
    for step in range(10):
        play.play("pizz", (62, 65, 69, 68, 69, 65)[step % 6], step * EIGHTH, .12, .42 + .045 * step)
        if step % 3 == 0:
            play.play("pizz", 38, step * EIGHTH, .2, .6 + .03 * step)
    for note in (38, 45, 50):
        play.play("strings", note, 0, 1.68, .5)
    play.bend("strings", 0, .35); play.bend("strings", .9, .6); play.bend("strings", 1.6, 1)
    for step, note in enumerate((74, 72, 69, 68, 65, 62)):
        play.play("xylophone", note, 2.5 + step * EIGHTH, .12, .55 - .04 * step)
        play.play("pizz", note - 12, 2.5 + step * EIGHTH, .12, .6 - .04 * step)
    play.play("bassoon", 50, 3.05, .16, .6); play.play("bassoon", 44, 3.24, .16, .55); play.play("bassoon", 45, 3.42, .5, .6)
    # Mit dem Wirbel hinauf zum Zeichen.
    for step, note in enumerate([n + 12 * o for o in range(3) for n in (57, 60, 62, 64, 67, 69)][:16]):
        play.play("harp", note, 3.68 + .78 * (step / 16) ** .85, .6, .45 + .03 * step, .002)
    for step in range(14):
        play.play("timpani", 45, 3.72 + step * .056, .1, .25 + .045 * step, .003)
    # Das Zeichen erscheint: ein Schlag, dann beginnt die Jig.
    for note in (38, 50, 57, 62, 69):
        play.play("strings", note, 4.5, .55, .85); play.play("horns", note, 4.5, .5, .8)
    play.play("timpani", 38, 4.5, 1, 1); play.play("taiko", 38, 4.5, 1, .95); play.play("kit", 49, 4.5, 2, .8)
    for step, note in enumerate((69, 72, 74)):
        play.play("fiddle", note, 4.5 + step * EIGHTH, .14, .75)

    for name, lines in TUNE.items():
        score = SCORE[name]
        first = start[name] + (.5 if name == "logo" else 0)
        for bar, line in enumerate(lines):
            at, (chord, *tokens) = first + bar, line.split()
            root, tones = CHORDS[chord]
            sneak, last = name == "snooper" and bar < 2, name == "end" and bar == len(lines) - 1
            gone = name == "names" and bar == 3          # bis der Auslöser klickt
            melody = read(tokens)

            if sneak:   # Auf Zehenspitzen mit dem Fernglas.
                for note, step, length in melody:
                    if note:
                        play.play("bassoon", note - 12, at + step * EIGHTH, .13 * length, .6)
                        play.play("pizz", note, at + step * EIGHTH, .12, .5)
                for step, note in ((0, 38), (3, 45)):
                    play.play("pizz", note - (12 if note > 40 else 0), at + step * EIGHTH, .2, .7)
                hits += [("tap", at + step * EIGHTH, .35) for step in (1, 4)]
                continue

            for stem, shift, power in score["lead"]:
                before = None
                for note, step, length in melody:
                    if not note:
                        continue
                    when, strong = at + step * EIGHTH, 1 if step == 0 else .93 if step == 3 else .82
                    short = stem in ("pizz", "xylophone", "bells", "celesta")
                    if note == before and stem in ("fiddle", "whistle", "recorder") and not last:   # Vorschlag, wie ihn Fiddler spielen
                        play.play(stem, note + shift + (1 if note % 12 in (4, 9) and chord not in ("D", "Bm", "G") and note % 12 == 4 else 2), when - .012, .035, .7 * power, .001)
                        when += .03
                    play.play(stem, note + shift, when, length * EIGHTH * (.6 if short else .97) if not last else 1.9, .82 * power * strong, .005)
                    before = note

            long = 2 if last else 1
            for stem in ("strings", "horns", "choir", "cello"):
                if stem in score:
                    level = score[stem]
                    voices = {"strings": [t for t in tones] + [root + 12], "horns": tones[1:4], "choir": [t + 12 for t in tones[1:4]], "cello": [root + 12 if root < 40 else root]}[stem]
                    for note in voices:
                        play.play(stem, note, at, (long if last else .7 if gone else 1.04), .62 * level + .12, .004)
                    play.bend(stem, at, .68 if not last else .9); play.bend(stem, at + .3, .9); play.bend(stem, at + .8, .74)
            if "harp" in score:
                for step, tone in enumerate((0, 2, 3, 4, 3, 2) if not last else (0, 1, 2, 3, 4)):
                    if not (gone and step > 3):
                        play.play("harp", tones[tone] + 12, at + step * (EIGHTH if not last else .07), .5 if not last else 2, (.62 if step % 3 == 0 else .48) * score["harp"] + .08)
            if "guitar" in score and not gone:   # Schlag: lang, kurz, lang, kurz
                for step, power, notes in ((0, .8, tones), (2, .5, tones[2:]), (3, .7, tones[1:]), (5, .48, tones[2:])) if not last else ((0, .8, tones),):
                    for string, note in enumerate(notes):
                        play.play("guitar", note, at + step * EIGHTH + .009 * (string if step in (0, 3) else len(notes) - string), .3 if not last else 2, power * score["guitar"], .002)
            if "dulcimer" in score and not last:
                for step, tone in enumerate((4, 2, 3, 4, 3, 2)):
                    play.play("dulcimer", tones[tone] + 12, at + step * EIGHTH, .25, (.6 if step % 3 == 0 else .42) * score["dulcimer"])
            if "accordion" in score and "accordion" not in [stem for stem, *_ in score["lead"]]:
                for step in (1, 2, 4, 5):
                    for note in tones[2:]:
                        play.play("accordion", note, at + step * EIGHTH, .1, .5 * score["accordion"])
            if "tuba" in score:
                play.play("tuba", root, at, .22, .8); play.play("tuba", root + 7 if root < 40 else root - 5, at + .5, .22, .7)
            if "bass" in score:
                fifth = root + 7 if root < 40 else root - 5
                if last:
                    play.play("bass", root, at, 2, .9)
                else:
                    play.play("bass", root, at, .42, .9 * score["bass"])
                    if not gone:
                        play.play("bass", fifth, at + .5, .3, .78 * score["bass"])
                        play.play("bass", root, at + 5 * EIGHTH, .14, .55 * score["bass"])

            # Schlagwerk: Rahmentrommel, Rassel, Schellenkranz, Klatschen.
            if last:
                hits += [("drum", at, 1.1)]
                play.play("timpani", 38, at, 2, .95); play.play("taiko", 38, at, 2, .9); play.play("kit", 49, at, 2, .75)
                for step, note in enumerate((74, 78, 81, 86, 90)):
                    play.play("bells", note, at + .07 * step, 1.5, .6)
                continue
            beat = score.get("beat", 0)
            for step, power in ((0, 1), (2, .42), (3, .78), (5, .5)):
                if not (gone and step > 3):
                    hits.append(("drum", at + step * EIGHTH, power * beat))
            if not gone:
                hits += [("tap", at + step * EIGHTH, power * beat) for step, power in ((1, .3), (3, .8), (4, .35))]
                hits += [("shake", at + step * EIGHTH, (.95 if step % 3 == 2 else .5) * score.get("shake", 0)) for step in range(6)]
                if "clap" in score:
                    hits.append(("clap", at + .5, score["clap"]))
                if "tambourine" in score:
                    for step, power in ((0, .5), (3, .75), (5, .4)):
                        play.play("kit", 54, at + step * EIGHTH, .1, power * score["tambourine"])

        # Jede neue Szene beginnt mit einem Akzent.
        if name not in ("logo", "snooper", "names", "write", "save"):
            play.play("taiko", 38, start[name], .6, .7)
            play.play("bells", CHORDS[lines[0].split()[0]][1][-1] + 12, start[name], .8, .55)

    # Wirbel in den Morgen, mit dem Durakkord geht die Sonne auf.
    dawn = start["end"]
    for step in range(18):
        play.play("timpani", 45, dawn - 1 + step * EIGHTH / 3, .1, .22 + .04 * step, .003)
    for step, note in enumerate([n + 12 * o for o in range(3) for n in (57, 59, 61, 64, 67)][:12]):
        play.play("harp", note, dawn - .5 + step * .041, .6, .4 + .04 * step, .002)
    play.play("kit", 49, dawn, 2, .85); play.play("timpani", 38, dawn, 1, 1); play.play("taiko", 38, dawn, 1, 1)
    play.play("kit", 49, start["people"], 2, .5); play.play("kit", 49, start["snooper"] + 2, 2, .45)
    return play, hits


# --- fluidsynth ------------------------------------------------------------------------

def midi(program, notes, swells):
    """Eine Spur als MIDI-Datei, 480 Ticks je halbe Sekunde."""
    def number(value):
        data = [value & 127]
        while value := value >> 7:
            data.insert(0, value & 127 | 128)
        return bytes(data)

    channel, tick = 9 if program is None else 0, lambda at: int(round(at * 960))
    events = [(0, 0, bytes([0xC0 | channel, program or 0]))] if program is not None else []
    for begin, end, note, power in notes:
        events += [(tick(begin), 2, bytes([0x90 | channel, note, power])), (tick(end), 1, bytes([0x80 | channel, note, 0]))]
    for (at, value), (until, target) in zip(swells, swells[1:] + swells[-1:]):   # weiche Übergänge
        steps = max(1, int((until - at) / .04))
        events += [(tick(at + (until - at) * i / steps), 0, bytes([0xB0 | channel, 11, int(value + (target - value) * i / steps)])) for i in range(steps)]
    data, now = b"\x00\xff\x51\x03" + (500000).to_bytes(3, "big"), 0
    for at, _, event in sorted(events, key=lambda event: event[:2]):
        data += number(at - now) + event
        now = at
    data += b"\x83\x60\xff\x2f\x00"
    return b"MThd" + struct.pack(">IHHH", 6, 0, 1, 480) + b"MTrk" + struct.pack(">I", len(data)) + data


def perform(play, folder, length):
    """Lässt alle Spuren spielen und gleicht sie an ihre Lautstärke im Mix an."""
    font = next((font for font in FONTS if Path(font).exists()), None)
    if not font:
        raise SystemExit("Kein Soundfont gefunden (Debian/Ubuntu: musescore-general-soundfont oder fluid-soundfont-gm).")

    def stem(name):
        program, level, *_ = STEMS[name]
        source, target = folder / f"{name}.mid", folder / f"{name}.wav"
        source.write_bytes(midi(program, play.notes[name], play.swell[name]))
        subprocess.run(["fluidsynth", "-ni", "-q", "-r", str(RATE), "-R", "0", "-C", "0", "-g", "0.6", "-O", "s16", "-T", "wav", "-o", "synth.dynamic-sample-loading=1", "-F", str(target), font, str(source)],
                       check=True, capture_output=True)
        with wave.open(str(target)) as file:
            sound = np.frombuffer(file.readframes(file.getnframes()), "<i2").reshape(-1, 2).T / 32768
        sound = np.pad(sound, ((0, 0), (0, max(0, length - sound.shape[1]))))[:, :length]
        # Lautstärke dort messen, wo die Spur wirklich spielt.
        blocks = sound.mean(0)[:length // 4800 * 4800].reshape(-1, 4800)
        power = np.sqrt(np.mean(blocks ** 2, axis=1))
        loud = np.sqrt(np.mean(power[power > power.max() * .2] ** 2)) if power.max() else 1
        return name, sound * 10 ** (level / 20) / loud

    with ThreadPoolExecutor(4) as pool:
        return dict(pool.map(stem, [name for name in STEMS if play.notes[name]]))


def curve(length, points):
    """Regler über die Zeit: Punkte aus Sekunde und Wert."""
    return np.interp(np.arange(length) / RATE, *zip(*points))


def music(scenes, duration):
    """Die fertige Musik ohne Hall und der Anteil, der in den Hall geht."""
    length = int(duration * RATE) + 4 * RATE
    play, hits = compose(scenes)
    start = {scene["name"]: scene["start"] / 1000 for scene in scenes}
    with tempfile.TemporaryDirectory() as folder:
        stems = perform(play, Path(folder), length)

    crowd, near, wet = np.zeros((2, length)), np.zeros((2, length)), np.zeros((2, length))
    fade = start["range"]
    # Mit der Reichweite verklingt alles Ferne: erst dumpf, dann still. Nur Flöte, Harfe und Streicher bleiben.
    distant = curve(length, [(0, 1), (fade + 1.1, 1), (fade + 3.0, 0), (fade + 4.85, 0), (fade + 5, 1)])
    for name, sound in stems.items():
        _, _, pan, reverb, low = STEMS[name]
        sides = np.array([band(side, low, 17000) for side in sound]) * np.array([[np.cos((pan + 1) * np.pi / 4)], [np.sin((pan + 1) * np.pi / 4)]]) * 1.414
        close = name in ("flute", "harp", "strings")
        if name == "flute":     # singt in der Szene erst, wenn es leise wird
            sides *= curve(length, [(0, 1), (fade, 1), (fade + .05, .25), (fade + 1.6, .3), (fade + 2.4, 1)])
        (near if close else crowd)[:] += sides
        wet += sides * reverb * (1 if close else distant)
    beats = Mix(length / RATE - 4)
    for kind, at, power in hits:
        at = max(0, at + rng.normal(0, .003))
        if kind == "drum":
            beats.add(drum(power), at, .25, 0, .12)
        elif kind == "tap":
            beats.add(tap(), at, .15 * power, .15, .25)
        elif kind == "shake":
            beats.add(old.shaker(), at, .075 * power, .4, .08)
        else:
            beats.add(old.clap(), at, .17 * power, -.12, .35)
    crowd += beats.dry[:, :length]
    wet += beats.wet[:, :length] * distant
    dull = np.array([band(side, 20, 600) for side in crowd])
    crowd = crowd * distant ** 1.6 + dull * distant ** .7 * (1 - distant) * 1.2

    dry = crowd + near
    shut = start["names"] + 3.72   # Atempause, wenn der Auslöser klickt
    return dry * curve(length, [(0, 1), (shut, 1), (shut + .03, 0), (shut + .26, 0), (shut + .28, 1)]), wet


# --- Geräusche, die es nur in diesem Film gibt ----------------------------------------------

def crackle(duration, density, low, high):
    """Knisterndes Papier: viele winzige Knackse."""
    sound = np.zeros(int(duration * RATE))
    for at in rng.uniform(0, duration - .012, int(duration * density)):
        begin, size = int(at * RATE), int(rng.uniform(.002, .010) * RATE)
        sound[begin:begin + size] += rng.standard_normal(size) * np.exp(-np.arange(size) / (size / 4)) * rng.uniform(.2, 1)
    return band(sound, low, high)


def page():
    t = seconds(.62)
    shape = np.sin(np.pi * np.clip(t / .62, 0, 1)) ** 1.4
    air = sweep(.62, 900, 4200, .8)[:len(t)] * shape
    return soften(air * .8 + crackle(.62, 420, 1400, 7000)[:len(t)] * (.25 + shape) * 1.1, .01, .08)


def paper_effects(mix, cues):
    """Bucht die neuen Geräusche ein und gibt die übrigen zurück."""
    rest = []
    for name, at, value in cues:
        when = at / 1000
        if name == "page":
            mix.add(page(), when, .50, .25, .25)
            t = seconds(.2)
            mix.add(soften(band(hiss(.2), 90, 900) * np.exp(-t / .03), .002), when + .47, .5, -.2, .25)
        elif name == "unfold":   # Die Kulisse klappt Stück für Stück auf.
            for step in range(7):
                t = seconds(.09)
                flap = band(hiss(.09), 500 + 160 * step, 3600 + 300 * step) * np.exp(-t / .014) + .5 * np.sin(2 * np.pi * (190 + 22 * step) * t) * np.exp(-t / .016)
                mix.add(soften(flap, .001), when + .06 + step * .055 + rng.uniform(0, .015), .24 - .015 * step, -.6 + .2 * step, .25)
            mix.add(crackle(.5, 220, 1200, 6000), when + .04, .35, .1, .25)
        elif name == "curtain":
            length = .8
            t = seconds(length)
            mix.add(sweep(length, 350, 1900)[:len(t)] * np.sin(np.pi * t / length) ** 1.5 * (.7 + .3 * np.sin(2 * np.pi * 13 * t)), when, .55, 0, .3)
            for step in range(12):
                mix.add(chime(98 + step % 4, .12, .4), when + .05 + step * .045, .018, (-1) ** step * (.1 + .07 * step), .3)
        elif name == "sweep":    # zwei Striche mit dem Besen
            for step in range(2):
                t = seconds(.34)
                mix.add(soften(band(hiss(.34), 1100, 6500) * np.sin(np.pi * t / .34) ** 1.3 * (.75 + .25 * np.sign(np.sin(2 * np.pi * 47 * t))), .01), when + .30 * step, .42, -.4 + .7 * step, .2)
        elif name == "coins":
            for step in range(26):
                t, base = seconds(.22), rng.uniform(2300, 4300)
                ring = sum(level * np.sin(2 * np.pi * base * ratio * t) * np.exp(-t / decay) for ratio, level, decay in ((1, 1, .05), (1.52, .6, .035), (2.31, .4, .025)))
                mix.add(soften(ring, .0006), when + .62 * (step / 26) ** .8 + rng.uniform(0, .02), .05 * rng.uniform(.5, 1), rng.uniform(-.1, .8), .3)
        elif name == "swipe":
            length = value / 1000
            t = seconds(length)
            mix.add(sweep(length, 1400, 3600)[:len(t)] * np.sin(np.pi * t / length) ** .8, when, .12, .1, .15)
        else:
            rest.append([name, at, value])
    return rest


# --- Stimme ----------------------------------------------------------------------------------

def speech(folder, scenes, length):
    """Die Sätze an ihren Platz, auf 48 kHz, aufgeräumt und gleichmäßig laut."""
    track = np.zeros(length)
    for scene in scenes:
        path = Path(folder) / f"{scene['name']}.npy"
        if not path.exists():
            continue
        sound = np.load(path).astype(float)
        spectrum = np.fft.rfft(sound)
        sound = np.fft.irfft(np.pad(spectrum, (0, len(sound) + 1 - len(spectrum))), 2 * len(sound)) * 2
        begin = int((scene["start"] / 1000 + VOICE) * RATE)
        track[begin:begin + len(sound)] += sound
    size = 1 << (length - 1).bit_length()
    frequency = np.fft.rfftfreq(size, 1 / RATE)
    lift = (1 - .22 * np.exp(-((np.log2(np.maximum(frequency, 1) / 300)) / .7) ** 2)   # weniger Mulm
            + .30 * np.exp(-((np.log2(np.maximum(frequency, 1) / 3600)) / .9) ** 2)    # mehr Klarheit
            + .25 * np.clip((frequency - 7000) / 4000, 0, 1))
    track = np.fft.irfft(np.fft.rfft(band(track, 85, 15000), size) * lift, size)[:length]
    level = envelope(track, .006, .09)
    limit = np.percentile(level[level > level.max() * .05], 45)
    track *= (np.maximum(level, limit) / limit) ** -.45    # Kompressor, etwa 2:1
    loud = np.abs(track) > .01
    return track / np.sqrt(np.mean(track[loud] ** 2)) * .135


def envelope(sound, attack, release):
    """Hüllkurve: steigt schnell, fällt langsam. In Schritten von einer Millisekunde."""
    step = RATE // 1000
    peaks = np.sqrt(np.mean(np.pad(sound, (0, -len(sound) % step)).reshape(-1, step) ** 2, axis=1))
    up, down, now, result = np.exp(-.001 / attack), np.exp(-.001 / release), 0., np.empty(len(peaks))
    for index, peak in enumerate(peaks):
        now = peak + (now - peak) * (up if peak > now else down)
        result[index] = now
    return np.interp(np.arange(len(sound)), np.arange(len(peaks)) * step, result)


def limiter(level, ceiling, ahead=5, release=.07):
    """Regelt vor jeder Spitze sanft herunter und danach langsam wieder hoch, verzerrt also nicht."""
    step = RATE // 1000
    peaks = np.pad(level, (0, -len(level) % step)).reshape(-1, step).max(1)
    wanted = np.pad(np.minimum(1, ceiling / np.maximum(peaks, 1e-9)), ahead, mode="edge")
    wanted = np.lib.stride_tricks.sliding_window_view(wanted, 2 * ahead + 1).min(1)
    back, now, gain = np.exp(-.001 / release), 1., np.empty(len(wanted))
    for index, goal in enumerate(wanted):
        now = min(goal, 1 + (now - 1) * back)
        gain[index] = now
    gain = np.convolve(np.pad(gain, ahead // 2, mode="edge"), np.ones(2 * (ahead // 2) + 1) / (2 * (ahead // 2) + 1), "valid")
    return np.interp(np.arange(len(level)), (np.arange(len(gain)) + .5) * step, gain)


# --- Mischung --------------------------------------------------------------------------------

def loudness(path):
    report = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr
    summary = report[report.rindex("Summary:"):]
    return tuple(float(re.search(pattern, summary)[1]) for pattern in (r"I:\s+(-?[\d.]+) LUFS", r"Peak:\s+(-?[\d.]+) dBFS"))


def save(path, sound):
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2); file.setsampwidth(2); file.setframerate(RATE)
        file.writeframes((np.clip(sound, -1, 1).T * 32767).astype("<i2").tobytes())


def write_soundtrack(targets, film, voice_folder):
    """targets: Dateien für die Fassung mit Stimme und die ohne (None lässt sie weg)."""
    duration, scenes = film["duration"] / 1000, film["scenes"]
    length = int(duration * RATE) + 4 * RATE
    tune, wet = music(scenes, duration)
    noises = Mix(duration)
    rest = paper_effects(noises, film["cues"])
    old.effects(noises, rest, scenes[-1]["start"] / 1000)
    hall = room(wet + noises.wet[:, :length] * .9)
    voice = speech(voice_folder, scenes, length)
    small = room(np.array([voice, voice]) * .10, 1.1)

    talking = np.clip(envelope(voice, .03, .28) / .05, 0, 1)
    results = []
    for target, spoken in zip(targets, (True, False)):
        if target is None:
            continue
        # Solange jemand spricht, treten Musik und Geräusche zurück, am meisten dort, wo die Stimme liegt.
        duck = talking if spoken else np.zeros(length)
        bed = tune + hall * .8
        middle = np.array([band(side, 700, 4200) for side in bed])
        mix = bed * (1 - .46 * duck) - middle * .30 * duck + noises.dry[:, :length] * .62 * (1 - .55 * duck)
        if spoken:
            heard, under = (np.sqrt(np.mean(band(sound, 300, 5000)[talking > .5] ** 2)) for sound in (voice * 1.95, mix.mean(0)))
            print(f"Stimme {20 * np.log10(heard / under):.1f} dB über Musik und Geräuschen")
            mix = mix + voice * 1.95 + small * 1.4
        mix = mix[:, :int(duration * RATE)]
        fade = int(.7 * RATE)
        mix[:, -fade:] *= np.linspace(1, 0, fade) ** 1.4
        mix = np.array([band(side, 30, 18500) for side in mix])
        gain = 10 ** ((-14 - 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)) / 20)
        for _ in range(3):   # auf -14 LUFS, Spitzen unter -1 dB
            result = mix * gain
            result = result * limiter(np.abs(result).max(0), .80)
            save(target, result)
            measured, peak = loudness(target)
            gain *= 10 ** ((-14 - measured) / 20)
            if abs(measured + 14) < .15:
                break
        results.append((str(target), measured, peak))
    return results
