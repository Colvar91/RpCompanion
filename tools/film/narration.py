"""Die Erzählstimme des Films: künstlich gesprochen mit Kokoro (Apache-Lizenz 2.0), auf diesem Rechner.

film.js zeigt denselben Text als Untertitel. Jeder Satz wird für sich gesprochen, so steht sein
Beginn genau fest; die Wörter darin verteilen sich nach der Länge ihrer Laute.

Benötigt kokoro-onnx und dessen zwei Modelldateien (siehe make_film.py).
"""

import json
import re
from pathlib import Path

import numpy as np

VOICE = "bf_emma"
RATE = 24000
GAP = 0.17      # Sekunden zwischen zwei Sätzen
SPEED = 1.1

# Was gesprochen wird. Abweichende Aussprache steht als {gezeigt|gesprochen}.
LINES = {
    "hook": "Your character has a story to tell. But the chat cuts it off, mid-sentence.",
    "logo": "Meet RP Companion. The chat window for roleplayers in Final Fantasy {XIV|fourteen}.",
    "write": "Write freely. {10,000|Ten thousand} characters, coloured as you type. One press of Enter, and it reads as a single post.",
    "tells": "Never miss your name. Mentions light up, and every tell gets its own tab.",
    "messenger": "Or its own window, like a messenger.",
    "snooper": "Crowded market? Pick someone, and the snooper shows only what they say and do.",
    "range": "Too loud? Shrink your earshot, and distant voices fade away.",
    "people": "Right-click a name to invite them, block them, or see their plate.",
    "names": "Taking screenshots? One click hides every name. Even yours.",
    "adverts": "Gil adverts? Filtered out.",
    "commands": "Commands? Explained as you type.",
    "save": "Your best scenes? Saved.",
    "look": "Night blue, or just like the game? Your choice.",
    "end": "RP Companion. Free, and in four languages. Your story. Your voice.",
}
PAUSE = {("end", 1): 0.45, ("end", 2): 0.5}   # Atempausen vor einem Satz


def words(sentence):
    """Die Wörter, wie sie gezeigt und wie sie gesprochen werden."""
    result = []
    for token in re.findall(r"\{[^}]*\}\S*|\S+", sentence):
        match = re.match(r"\{([^|]*)\|([^}]*)\}(.*)", token)
        result.append((match[1] + match[3], match[2] + match[3]) if match else (token, token))
    return result


def trim(sound, floor=0.014):
    loud = np.flatnonzero(np.abs(sound) > floor)
    return sound[max(0, loud[0] - int(0.01 * RATE)):loud[-1] + int(0.05 * RATE)]


def speak(models, folder, voice=VOICE):
    """Spricht alle Zeilen; liefert je Abschnitt Länge, Sätze und Wörter und legt die Töne in folder ab."""
    from kokoro_onnx import Kokoro

    folder = Path(folder)
    folder.mkdir(parents=True, exist_ok=True)
    engine = Kokoro(str(Path(models) / "kokoro-v1.0.onnx"), str(Path(models) / "voices-v1.0.bin"))
    language = "en-gb" if voice[0] == "b" else "en-us"
    weigh = lambda text: len(re.sub(r"[ˈˌ\s]", "", engine.tokenizer.phonemize(text, language))) + (3.0 if text[-1] in ",:" else 0.5)
    result = {}
    for name, line in LINES.items():
        sounds, sentences, now = [], [], 0.0
        for number, sentence in enumerate(re.split(r"(?<=[.?!]) ", line)):
            spoken = words(sentence)
            sound, rate = engine.create(" ".join(word for _, word in spoken), voice=voice, speed=SPEED, lang=language)
            assert rate == RATE
            sound = trim(sound)
            if number:
                gap = PAUSE.get((name, number), GAP)
                sounds.append(np.zeros(int(gap * RATE)))
                now += gap
            sizes, length = np.array([weigh(word) for _, word in spoken]), len(sound) / RATE
            begins = now + np.concatenate([[0], np.cumsum(sizes)[:-1]]) / sizes.sum() * length
            sentences.append([[shown, round(float(begin), 3)] for (shown, _), begin in zip(spoken, begins)])
            sounds.append(sound)
            now += length
        np.save(folder / f"{name}.npy", np.concatenate(sounds).astype(np.float32))
        result[name] = {"length": round(now, 3), "sentences": sentences}
    (folder / "narration.json").write_text(json.dumps(result, indent=1, ensure_ascii=False), encoding="utf8")
    return result
