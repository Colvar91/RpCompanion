"""Musik, Geräusche und Stimme des Videos (siehe make_video.py), alles berechnet.

120 Schläge je Minute, ein Takt dauert also zwei Sekunden; die Szenen wechseln auf dem Takt.
Welche Geräusche wann kommen, meldet das Video selbst (cue() in tools/video/video.js). Die Stimme
liegt fertig in tools/video/narration.ogg (make_narration.py).

Benötigt NumPy sowie ffmpeg.
"""

import subprocess
import wave
from pathlib import Path

import numpy as np

NARRATION = Path(__file__).resolve().parent / "video" / "narration.ogg"

RATE = 48000
BEAT = 0.5
BAR = 4 * BEAT
VOICE = 1.75    # Lautstärke der Stimme über der Musik

rng = np.random.default_rng(14)


def seconds(duration):
    return np.arange(int(duration * RATE)) / RATE


def pitch(note):
    return 440 * 2 ** ((note - 69) / 12)


def band(sound, low, high):
    """Lässt nur Töne zwischen low und high durch, mit weichen Flanken."""
    size = 1 << (len(sound) - 1).bit_length()
    spectrum = np.fft.rfft(sound, size)
    frequency = np.maximum(np.fft.rfftfreq(size, 1 / RATE), 1e-3)
    spectrum *= 1 / np.sqrt(1 + (low / frequency) ** 4) / np.sqrt(1 + (frequency / high) ** 4)
    return np.fft.irfft(spectrum, size)[:len(sound)]


def hiss(duration):
    return rng.standard_normal(int(duration * RATE))


def soften(sound, attack=0.004, release=0.02):
    """Nimmt Anfang und Ende das Knacken."""
    a, r = min(len(sound), int(attack * RATE)), min(len(sound), int(release * RATE))
    sound = sound.copy()
    sound[:a] *= np.linspace(0, 1, a)
    sound[len(sound) - r:] *= np.linspace(1, 0, r)
    return sound


class Mix:
    """Eine Stereospur; reverb sagt, wie viel davon in den Hall geht."""

    def __init__(self, duration):
        self.dry = np.zeros((2, int(duration * RATE) + 4 * RATE))
        self.wet = np.zeros_like(self.dry)

    def add(self, sound, at, volume=1.0, pan=0.0, reverb=0.2):
        start = int(at * RATE)
        if start < 0:
            sound, start = sound[-start:], 0
        sound = sound[:self.dry.shape[1] - start]
        for side, gain in enumerate((np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4))):
            part = sound * gain * volume * 1.414
            self.dry[side, start:start + len(sound)] += part
            self.wet[side, start:start + len(sound)] += part * reverb


def room(sound, length=2.4):
    """Hall wie in einem Saal aus Holz: Rauschen, das ausklingt und dabei dunkler wird."""
    t = seconds(length)
    size = 1 << (len(sound[0]) + len(t)).bit_length()
    result = []
    for side in sound:
        tail = band(hiss(length), 180, 5200) * np.exp(-3.6 * t) + band(hiss(length), 180, 1700) * np.exp(-2.1 * t) * 0.7
        tail[:int(0.012 * RATE)] = 0
        tail /= np.sqrt(np.sum(tail ** 2))
        result.append(np.fft.irfft(np.fft.rfft(side, size) * np.fft.rfft(tail, size), size)[:len(side)])
    return np.array(result)


# --- Instrumente ------------------------------------------------------------------

def lute(note, duration=1.6, bright=1.0):
    """Gezupfte Saite; hohe Obertöne verklingen zuerst."""
    t, base = seconds(duration), pitch(note)
    sound = np.zeros_like(t)
    for k in range(1, 22):
        frequency = base * k * np.sqrt(1 + 0.00012 * k * k)
        if frequency > 11000:
            break
        strength = abs(np.sin(np.pi * k * 0.21)) / k ** (1.35 - 0.25 * bright)
        sound += strength * np.sin(2 * np.pi * frequency * t + k) * np.exp(-t * (1.9 + 0.75 * k) * (base / 220) ** 0.35)
    sound[:int(0.012 * RATE)] += band(hiss(0.012), 900, 5000) * 0.12
    return soften(sound, 0.002, 0.06) * 0.55


def whistle(note, duration, previous=None):
    """Holzflöte mit Vibrato und etwas Atem."""
    t = seconds(duration + 0.09)
    base = np.full_like(t, pitch(note))
    if previous:
        base *= (pitch(previous) / pitch(note)) ** np.exp(-t / 0.014)
    base *= 1 + 0.0062 * np.sin(2 * np.pi * 5.3 * t) * np.clip((t - 0.16) / 0.25, 0, 1)
    phase = 2 * np.pi * np.cumsum(base) / RATE
    tone = np.sin(phase) + 0.30 * np.sin(2 * phase + 0.4) + 0.13 * np.sin(3 * phase + 1) + 0.04 * np.sin(4 * phase)
    breath = band(hiss(len(t) / RATE), pitch(note) * 0.9, pitch(note) * 3.2)[:len(t)] * 0.13
    chiff = band(hiss(len(t) / RATE), 1500, 6000)[:len(t)] * np.exp(-t / 0.022) * 0.25
    swell = np.clip(t / 0.045, 0, 1) * (0.82 + 0.18 * np.clip(t / 0.4, 0, 1)) * np.clip((duration + 0.09 - t) / 0.09, 0, 1)
    return (tone * 0.5 + breath + chiff) * swell


def strings(note, duration, detune):
    t, sound = seconds(duration + 0.7), 0
    for offset in (-detune, 0, detune):
        base = pitch(note + offset) * (1 + 0.0011 * np.sin(2 * np.pi * (4.1 + offset) * t))
        phase = 2 * np.pi * np.cumsum(base) / RATE + rng.uniform(0, 6)
        sound = sound + sum(np.sin(k * phase) / k ** 1.55 for k in range(1, 9))
    swell = np.clip(t / 0.35, 0, 1) ** 1.4 * np.clip((duration + 0.7 - t) / 0.7, 0, 1) ** 1.2
    return sound * swell / 6


def bass(note, duration):
    t, base = seconds(duration), pitch(note)
    # Kräftige Obertöne, damit man die Töne auch aus dem Handylautsprecher hört.
    sound = np.sin(2 * np.pi * base * t) + sum(level * np.sin(2 * np.pi * k * base * t) * np.exp(-k * 1.7 * t)
                                               for k, level in ((2, 0.85), (3, 0.6), (4, 0.38), (5, 0.22), (6, 0.12)))
    return soften(sound * np.exp(-1.9 * t), 0.005, 0.05)


def drum(strength=1.0):
    t = seconds(0.42)
    sweep = 2 * np.pi * np.cumsum(50 + 66 * np.exp(-t / 0.032)) / RATE
    return soften(np.sin(sweep) * np.exp(-t / 0.115) + band(hiss(0.42), 60, 700) * np.exp(-t / 0.016) * 0.7, 0.001) * strength


def tap():
    t = seconds(0.16)
    return soften(band(hiss(0.16), 1100, 4200) * np.exp(-t / 0.024) * 0.8 + np.sin(2 * np.pi * 205 * t) * np.exp(-t / 0.035) * 0.55, 0.001)


def shaker():
    t = seconds(0.07)
    return soften(band(hiss(0.07), 5200, 12000) * np.exp(-((t - 0.016) / 0.017) ** 2), 0.002)


def clap():
    t, sound = seconds(0.26), 0
    for delay in (0, 0.011, 0.021, 0.030):
        sound = sound + np.where(t >= delay, np.exp(-np.maximum(t - delay, 0) / (0.007 if delay < 0.03 else 0.055)), 0)
    return soften(band(hiss(0.26), 900, 4800) * sound * 0.5, 0.001)


def chime(note, duration=1.8, bright=1.0):
    t, base = seconds(duration), pitch(note)
    sound = sum(level * np.sin(2 * np.pi * base * ratio * t) * np.exp(-t * decay)
                for ratio, level, decay in ((1, 1, 2.4), (2.0, 0.42, 3.4), (2.76, 0.34 * bright, 5), (5.4, 0.16 * bright, 9), (8.93, 0.06 * bright, 15)))
    return soften(sound, 0.002, 0.08) * 0.5


# --- Musik ------------------------------------------------------------------------

CHORDS = {   # Grundton im Bass und Töne der Begleitung
    "Dm": (38, (50, 57, 62, 65, 69)), "Bb": (34, (46, 53, 58, 62, 65)), "F": (41, (53, 60, 65, 69, 72)), "C": (36, (48, 55, 60, 64, 67)),
    "Gm": (43, (55, 62, 67, 70, 74)), "A": (45, (45, 52, 57, 61, 64)), "D": (38, (50, 57, 62, 66, 69)), "G": (43, (43, 50, 55, 59, 62)),
}
PIECES = {   # je Szene ihre Takte: Akkord und Melodie aus Ton und Länge in Schlägen; None ist eine Pause
    "logo": [
        ("Dm", [(69, .5), (74, .5), (77, 1), (76, .5), (74, .5), (81, 1)]),
        ("Bb", [(77, 1.5), (74, .5), (70, .5), (74, .5), (77, 1)]),
        ("C", [(79, 1), (76, .5), (79, .5), (84, 2)])],
    "write": [
        ("F", [(81, 1), (79, .5), (77, .5), (72, 1), (77, 1)]),
        ("C", [(76, 1.5), (74, .5), (76, .5), (79, .5), (76, 1)]),
        ("Dm", [(74, .5), (76, .5), (77, .5), (81, .5), (86, 1), (81, 1)])],
    "tells": [
        ("Bb", [(82, 1), (81, .5), (79, .5), (77, 1), (74, 1)]),
        ("F", [(84, 1), (81, .5), (77, .5), (81, 1), (79, .5), (77, .5)]),
        ("C", [(79, 1), (76, .5), (72, .5), (76, .5), (79, .5), (84, 1)])],
    "messenger": [
        ("Bb", [(74, .5), (77, .5), (82, 1), (81, .5), (77, .5), (74, 1)]),
        ("Gm", [(79, 1), (82, .5), (81, .5), (79, 1), (74, 1)])],
    "snooper": [
        ("C", [(None, 2), (79, .5), (76, .5), (72, .5), (76, .5)]),
        ("Dm", [(81, 1), (77, .5), (74, .5), (76, .5), (77, .5), (81, 1)]),
        ("Gm", [(82, 1), (81, .5), (79, .5), (77, 1), (79, 1)])],
    "range": [
        ("Bb", [(86, 1.5), (84, .5), (82, 1), (77, 1)]),
        ("F", [(81, 1), (84, 1), (81, .5), (79, .5), (77, 1)])],
    "names": [
        ("C", [(79, 1.5), (76, .5), (72, .5), (76, .5), (79, 1)]),
        ("Bb", [(77, .5), (79, .5), (81, .5), (82, .5), (86, 1), (82, 1)]),
        ("F", [(84, 1), (81, .5), (77, .5), (81, 1), (84, 1)])],
    "look": [
        ("Gm", [(82, 1), (81, .5), (79, .5), (74, 1), (79, 1)]),
        ("A", [(81, 1), (79, .5), (76, .5), (73, .5), (76, .5), (81, 1)])],
    "end": [
        ("D", [(78, 1), (81, 1), (86, 2)]),
        ("G", [(83, 1), (81, .5), (79, .5), (74, 1), (79, .5), (81, .5)]),
        ("D", [(78, .5), (76, .5), (74, 3)])],
}


def bars(scenes):
    """Jeder Takt mit Szene, Nummer darin, Beginn, Akkord und Melodie."""
    for scene in scenes:
        for index, (chord, melody) in enumerate(PIECES.get(scene["name"], [])):
            yield scene["name"], index, scene["start"] / 1000 + index * BAR, chord, melody


def music(mix, scenes):
    # Auftakt: ein Bordunton und ein nervöses Zupfen, das am Limit abreißt.
    drone = soften(strings(38, 1.05, 0.06) + 0.6 * strings(45, 1.05, 0.05), 0.02, 0.04)[:int(1.49 * RATE)]
    mix.add(soften(drone, 0.02, 0.012), 0, 0.30, reverb=0.25)
    for step in range(12):
        mix.add(lute((62, 65, 69, 65)[step % 4], 0.5, 0.7), step * BEAT / 4, 0.16 + 0.016 * step, pan=0.3 * (-1) ** step, reverb=0.3)
    for step, note in enumerate((69, 68, 65, 62)):   # drei Töne Enttäuschung und einer obendrauf
        mix.add(lute(note, 0.9, 0.4), 2.0 + step * 0.25, 0.30, reverb=0.5)

    for scene, bar, start, chord, melody in bars(scenes):
        root, tones = CHORDS[chord]
        bright, final = scene == "end", bar == len(PIECES[scene]) - 1
        last, quiet = bright and final, scene == "snooper" and bar == 0
        # Beim Schreiben hält sich die Musik zurück, zum Morgen hin wird sie voller.
        power = {"write": 0.72, "snooper": 0.9, "end": 1.12}.get(scene, 1.0)
        for index, note in enumerate(tones):
            for pan, detune in ((-0.7, 0.05), (0.7, 0.08)):
                mix.add(strings(note, BAR if not last else 1.3, detune), start, (0.050 if quiet else 0.080) * (1.3 if bright else power), pan, 0.35)

        # Harfe in Achteln, ab dem Morgen in doppelter Höhe dazu.
        pattern = (0, 1, 2, 3, 4, 3, 2, 1)
        for step, tone in enumerate(pattern):
            if last and step > 4 or quiet and step < 4:
                continue
            mix.add(lute(tones[tone] + 12, 1.5), start + step * BEAT / 2, 0.155 if step % 4 else 0.20, pan=-0.35 + 0.1 * tone, reverb=0.4)
            if bright or scene == "logo":
                mix.add(lute(tones[tone] + 24, 1.0, 1.3), start + step * BEAT / 2 + BEAT / 4, 0.05, pan=0.5, reverb=0.6)
        if quiet:   # Auf Zehenspitzen mit dem Fernglas.
            for step, note in enumerate((60, 63, 62, 63, 60, 55)):
                mix.add(lute(note, 0.22, 0.5), start + step * BEAT / 3, 0.34, pan=0.15 * (-1) ** step, reverb=0.3)

        for step, length, up in ((0, 0.9, 0), (1.5, 0.4, 0), (2, 0.7, 7), (3, 0.6, 0)):
            if not (last and step or quiet and step < 2):
                mix.add(bass(root + up if root + up < 46 else root + up - 12, length if not last else 1.9), start + step * BEAT, 0.165 * power, reverb=0.04)

        # Schlagwerk: Rahmentrommel, Rassel, ab der Mitte Klatschen.
        if not last:
            for step, strength in ((0, 1), (1.5, 0.55), (2, 0.85), (3.5, 0.5)):
                if not (quiet and step < 2):
                    mix.add(drum(strength), start + step * BEAT, 0.44 * power, reverb=0.10)
            for beat in (1, 3):
                if not (quiet and beat == 1):
                    mix.add(tap(), start + beat * BEAT, 0.27 * power, pan=0.12, reverb=0.25)
                    if scene in ("tells", "messenger", "names", "end") or scene == "look" and not final:
                        mix.add(clap(), start + beat * BEAT, 0.27, pan=-0.1, reverb=0.35)
            for step in range(16):
                if not quiet and scene != "logo":
                    mix.add(shaker(), start + step * BEAT / 4 + (0.012 if step % 2 else 0), (0.12 if step % 4 == 2 else 0.055) * power, pan=0.4, reverb=0.08)
        else:
            mix.add(drum(1), start, 0.5, reverb=0.3)
        if scene == "look" and final:   # Wirbel in den Morgen
            for step in range(16):
                mix.add(tap(), start + BAR / 2 + step * BEAT / 8, 0.05 + 0.014 * step, pan=0.2, reverb=0.3)

        time, previous = start, None
        for note, beats in melody:
            if note:
                length = beats * BEAT
                mix.add(whistle(note, length * 0.94 if not last else length, previous), time + 0.006, 0.150, pan=0.08, reverb=0.55)
                mix.add(lute(note, 1.2, 1.2), time, 0.13, pan=-0.12, reverb=0.4)
                if bright:
                    mix.add(whistle(note - 12, length * 0.94), time + 0.006, 0.075, pan=-0.3, reverb=0.55)
            time, previous = time + beats * BEAT, note
    for step, note in enumerate((62, 66, 69, 74, 78, 81, 86)):   # zum Schlusston, dem letzten Takt
        mix.add(chime(note + 12, 1.6, 0.6), start + step * 0.055, 0.05, pan=-0.6 + 0.2 * step, reverb=0.8)


# --- Geräusche ----------------------------------------------------------------------

def sweep(duration, low, high, shape=1.0):
    """Rauschen, dessen Klangfarbe von low nach high wandert."""
    t, result, steps = seconds(duration), 0, 14
    for index in range(steps):
        centre = low * (high / low) ** (index / (steps - 1))
        place = (t / duration) ** shape * (steps - 1)
        result = result + band(hiss(duration), centre * 0.7, centre * 1.4)[:len(t)] * np.clip(1 - np.abs(place - index), 0, 1)
    return result


def effects(mix, cues, morning):
    """morning: ab wann die Musik in Dur steht, in Sekunden."""
    keys = [soften(band(hiss(0.03), 1300 + 260 * i, 5200 + 500 * i) * np.exp(-seconds(0.03) / 0.0045)
                   + np.sin(2 * np.pi * (260 + 34 * i) * seconds(0.03)) * np.exp(-seconds(0.03) / 0.007) * 0.5, 0.0006, 0.004) for i in range(6)]
    whoosh = sweep(0.75, 260, 2600, 0.8) * np.sin(np.pi * seconds(0.75) / 0.75) ** 2

    for index, (name, at, value) in enumerate(cues):
        at, pan = at / 1000, rng.uniform(-0.3, 0.3)
        if name == "type":
            mix.add(keys[rng.integers(6)], at, 0.26 * value, pan, 0.08)
        elif name == "pop":
            t = seconds(0.09)
            mix.add(soften(np.sin(2 * np.pi * np.cumsum(420 + 60 * (index % 5) + 500 * np.exp(-t / 0.012)) / RATE) * np.exp(-t / 0.02)), at, 0.13 * value, pan + 0.3, 0.2)
        elif name == "tick":
            t = seconds(0.12)
            mix.add(soften(np.sin(2 * np.pi * rng.uniform(780, 1500) * t) * np.exp(-t / 0.016), 0.0008), at, 0.12 * value, pan * 2, 0.35)
        elif name == "limit":
            t = seconds(0.55)
            buzz = np.sign(np.sin(2 * np.pi * 98 * t)) + np.sign(np.sin(2 * np.pi * 104 * t))
            mix.add(soften(band(buzz, 70, 1100) * np.where(t < 0.13, 1, np.where((t > 0.18) & (t < 0.42), 1, 0)), 0.003), at, 0.15, 0, 0.2)
            mix.add(drum(1), at, 0.6, 0, 0.3)
        elif name == "rise":
            length = value / 1000
            t = seconds(length)
            mix.add(soften(sweep(length, 300, 7000, 1.2) * (t / length) ** 2.2, 0.01, 0.008), at, 0.50, 0, 0.25)
            tone = np.sin(2 * np.pi * np.cumsum(146.8 * 2 ** (2 * (t / length) ** 1.5)) / RATE)
            mix.add(soften(tone * (t / length) ** 2, 0.01, 0.008), at, 0.10, 0, 0.3)
        elif name == "boom":
            t = seconds(1.6)
            low = np.sin(2 * np.pi * np.cumsum(38 + 70 * np.exp(-t / 0.05)) / RATE) * np.exp(-t / 0.36)
            mix.add(soften(low, 0.002, 0.2), at, 0.62, 0, 0.12)
            mix.add(soften(band(hiss(1.6), 1800, 9000) * np.exp(-t / 0.33), 0.001, 0.2), at, 0.15, 0, 0.5)
            for step, note in enumerate((74, 77, 81, 86, 89, 93)):
                mix.add(chime(note, 1.6), at + step * 0.035, 0.08, -0.5 + 0.2 * step, 0.7)
        elif name == "quill":
            length = value / 1000
            t = seconds(length)
            scratch = band(hiss(length), 2600, 7800)[:len(t)] * (0.35 + 0.65 * np.abs(np.sin(2 * np.pi * 8.5 * t + 3 * np.sin(5 * t))))
            mix.add(soften(scratch, 0.03, 0.05), at, 0.075, -0.25, 0.2)
        elif name == "sparkle":
            for step, note in enumerate((86, 90, 93, 98) if at > morning else (86, 89, 93, 98)):
                mix.add(chime(note, 1.0), at + step * 0.05, 0.075 * value, -0.4 + 0.27 * step, 0.7)
        elif name == "whoosh":
            mix.add(whoosh, at - 0.05, 0.62 * value, 0.1, 0.25)
        elif name == "window":
            mix.add(whoosh[:int(0.4 * RATE)] * np.linspace(1, 0, int(0.4 * RATE)), at, 0.4, 0, 0.2)
        elif name == "cut":
            mix.add(chime(81, 0.9), at, 0.11, 0.2, 0.5)
        elif name in ("key", "click"):
            deep = name == "key"
            t = seconds(0.12)
            press = band(hiss(0.12), 500, 3800) * np.exp(-t / 0.008) + np.sin(2 * np.pi * (120 if deep else 420) * t) * np.exp(-t / (0.03 if deep else 0.008))
            mix.add(soften(press, 0.0006), at, 0.62 if deep else 0.26, 0.1, 0.12)
            mix.add(soften(band(hiss(0.05), 1500, 6000) * np.exp(-seconds(0.05) / 0.005), 0.0006), at + (0.085 if deep else 0.05), 0.16, 0.1, 0.1)
        elif name == "send":
            t = seconds(0.2)
            mix.add(soften(np.sin(2 * np.pi * np.cumsum(520 + 700 * (t / 0.2) ** 0.6) / RATE) * np.exp(-t / 0.07)), at, 0.15 * value, 0.15, 0.4)
        elif name == "bell":
            mix.add(chime(86, 1.8), at, 0.24, -0.1, 0.6)
            mix.add(chime(93, 1.8), at + 0.11, 0.22, 0.1, 0.6)
        elif name == "tab":
            mix.add(chime(81, 0.7, 0.4), at, 0.13 * value, 0.1, 0.4)
            mix.add(chime(88, 0.7, 0.4), at + 0.07, 0.11 * value, 0.2, 0.4)
        elif name == "lens":
            mix.add(sweep(0.24, 700, 1500) * np.sin(np.pi * seconds(0.24) / 0.24) ** 2, at, 0.34, 0, 0.15)
        elif name == "lock":
            for step in range(2):
                mix.add(soften(chime(93, 0.14, 0.3), 0.001, 0.05), at + step * 0.08, 0.14, 0, 0.3)
        elif name == "notch":
            t = seconds(0.03)
            mix.add(soften(np.sin(2 * np.pi * (1500 - 5 * index) * t) * np.exp(-t / 0.005), 0.0006, 0.005), at, 0.36 * value, 0.1, 0.1)
        elif name == "fade":
            t = seconds(0.4)
            mix.add(soften(np.sin(2 * np.pi * np.cumsum(520 - 260 * t / 0.4) / RATE) * np.exp(-t / 0.13)), at, 0.09, 0.3, 0.5)
        elif name == "swap":
            for step in range(9):
                mix.add(chime(81 + (0, 3, 5, 7, 10, 12, 15, 17, 19)[step], 0.5, 0.7), at + step * 0.045, 0.075, -0.5 + 0.12 * step, 0.55)
        elif name == "shutter":
            t = seconds(0.06)
            for delay, volume in ((0, 0.55), (0.075, 0.42)):
                mix.add(soften(band(hiss(0.06), 900, 8000) * np.exp(-t / 0.010), 0.0006), at + delay, volume, 0, 0.2)
        elif name == "wipe":
            length = value / 1000
            mix.add(sweep(length, 500, 3200) * np.sin(np.pi * seconds(length) / length) ** 1.6, at, 0.34, 0, 0.35)
        else:
            raise ValueError(f"Unbekanntes Geräusch: {name}")


def limit(sound, ceiling):
    """Nimmt Spitzen kurz vorher zurück, statt sie abzuschneiden."""
    step = 48
    peaks = np.abs(np.resize(sound, -(-len(sound) // step) * step)).reshape(-1, step).max(1)
    for _ in range(3):   # auch die Nachbarn, damit die Lautstärke rechtzeitig unten ist
        peaks = np.maximum(peaks, np.maximum(np.roll(peaks, 1), np.roll(peaks, -1)))
    gain = np.convolve(np.minimum(1, ceiling / np.maximum(peaks, 1e-6)), np.hanning(9) / np.hanning(9).sum(), "same")
    return sound * np.interp(np.arange(len(sound)), np.arange(len(gain)) * step + step / 2, gain)


def speech(video, length):
    """Die Stimme, an ihre Stellen gesetzt, und wie stark sie gerade zu hören ist (0 bis 1)."""
    track, presence = np.zeros(length), np.zeros(length)
    if not video["voice"]:
        return track, presence
    raw = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(NARRATION), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"], capture_output=True, check=True).stdout
    source = np.frombuffer(raw, np.float32).astype(float)
    for line in video["voice"]:
        start, first, count = (int(line[key] / 1000 * RATE) for key in ("at", "from", "length"))
        part = source[first:first + count]
        track[start:start + len(part)] += part
        presence[start:start + len(part)] = 1
    # Näher und klarer: Brummen weg, etwas mehr Glanz, laute und leise Silben angeglichen.
    track = band(track, 85, 15000)
    track = track + 0.35 * band(track, 2600, 7500)
    size = int(0.03 * RATE)
    level = np.sqrt(np.convolve(track ** 2, np.ones(size) / size, "same") + 1e-9)
    track = limit(track * (np.maximum(level, 0.03) / 0.09) ** -0.45, 0.33)
    fade = int(0.16 * RATE)
    return track, np.convolve(presence, np.hanning(fade) / np.hanning(fade).sum(), "same")


def write_soundtrack(path, video):
    duration = video["duration"] / 1000
    tune, noises = Mix(duration), Mix(duration)
    music(tune, video["scenes"])
    effects(noises, video["cues"], video["scenes"][-1]["start"] / 1000)
    voice, presence = speech(video, tune.dry.shape[1])
    # Spricht sie, treten Musik und Geräusche zurück.
    hush, calm = 1 - 0.70 * presence, 1 - 0.55 * presence
    result = tune.dry * hush + noises.dry * 0.95 * calm + room(tune.wet * hush + noises.wet * calm) * 0.85
    result = result[:, :int(duration * RATE)]
    fade = int(0.5 * RATE)
    result[:, -fade:] *= np.linspace(1, 0, fade) ** 1.5
    result = np.array([band(side, 28, 19000) for side in result])
    # Spitzen weich begrenzen; das ergibt rund -14 LUFS, wie es TikTok und X erwarten.
    result /= np.percentile(np.abs(result), 99.7) / (0.50 if video["voice"] else 0.62)
    result = result + voice[:result.shape[1]] * VOICE
    result = np.tanh(result * 1.05) * 0.93
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((result.T * 32767).astype("<i2").tobytes())
