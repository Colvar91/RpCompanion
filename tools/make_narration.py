"""Spricht den Text des Vorstellungsvideos (siehe make_video.py) und hält fest, wann welcher Laut kommt.

    python tools/make_narration.py ORDNER

Die Stimme ist berechnet, und zwar mit Kokoro (82M, Version 1.0, Apache 2.0). Im ORDNER liegen
das Modell als kokoro.onnx (onnx-community/Kokoro-82M-v1.0-ONNX, model_quantized.onnx) und die
Stimme als af_heart.bin. Nur nötig, wenn sich der Text ändert: Das Ergebnis,
tools/video/narration.ogg und narration.js, gehört ins Repository.

SCRIPT enthält je Szene den Text und seine Lautschrift; beide haben gleich viele Wörter.
Benötigt NumPy, onnx und onnxruntime (pip install numpy onnx onnxruntime) sowie ffmpeg.
"""

import json
import subprocess
import sys
from pathlib import Path

import numpy as np
import onnx
import onnxruntime

HERE = Path(__file__).resolve().parent / "video"
RATE = 24000
VOICE = "af_heart"
STEP = 600          # so viele Werte lang ist eine Zeiteinheit des Modells: 25 ms
PAUSE = 0.25        # Stille zwischen den Sätzen in der Datei

SCRIPT = [
    ("hook", 1.0, "Ever had your best line eaten by the chat limit?",
     "ˈɛvəɹ hæd jʊɹ bˈɛst lˈIn ˈiʔn bI ðə ʧˈæt lˈɪmət?"),
    ("logo", 1.0, "Not anymore! This is RP Companion, the chat window for roleplayers.",
     "nˈɑt ˌɛnimˈɔɹ! ðˈɪs ɪz ˌɑɹpˈi kəmpˈænjən, ðə ʧˈæt wˈɪndO fəɹ ɹˈOlplˌAəɹz."),
    ("write", 1.04, "Write as much as you like, coloured as you type. Press Enter once, and long posts are split for you.",
     "ɹˈIt æz mˈʌʧ æz ju lˈIk, kˈʌləɹd æz ju tˈIp. pɹˈɛs ˈɛntəɹ wˈʌns, ænd lˈɔŋ pˈOsts ɑɹ splˈɪt fɔɹ ju."),
    ("tells", 1.0, "Someone says your name? It lights up. And every tell gets its own tab.",
     "sˈʌmwˌʌn sˈɛz jʊɹ nˈAm? ɪt lˈIts ˈʌp. ænd ˈɛvəɹi tˈɛl ɡˈɛts ɪts ˈOn tˈæb."),
    ("messenger", 1.04, "Or switch on the messenger, and everyone gets their own window.",
     "ɔɹ swˈɪʧ ˌɔn ðə mˈɛsᵊnʤəɹ, ænd ˈɛvəɹiwˌʌn ɡˈɛts ðɛɹ ˈOn wˈɪndO."),
    ("snooper", 1.0, "Nosy? So am I. The snooper only shows what your target says and does.",
     "nˈOzi? sˌO æm ˈI. ðə snˈupəɹ ˈOnli ʃˈOz wʌt jʊɹ tˈɑɹɡət sˈɛz ænd dˈʌz."),
    ("range", 1.0, "Too crowded? Just listen to the people near you.",
     "tˈu kɹˈWdᵻd? ʤˈʌst lˈɪsᵊn tə ðə pˈipᵊl nˈɪɹ ju."),
    ("names", 1.0, "Time for a screenshot! One click hides every name, even yours.",
     "tˈIm fəɹ ə skɹˈinʃˌɑt! wˈʌn klˈɪk hˈIdz ˈɛvəɹi nˈAm, ˈivən jˈʊɹz."),
    ("look", 1.0, "Dress it in night blue, or like the game's own chat.",
     "dɹˈɛs ɪt ɪn nˈIt blˈu, ɔɹ lˈIk ðə ɡˈAmz ˈOn ʧˈæt."),
    ("end", 1.0, "It's free, and it's on GitHub. See you at the tavern!",
     "ɪts fɹˈi, ænd ɪts ˌɔn ɡˈɪthˌʌb. sˈi ju æt ðə tˈævəɹn!"),
]

# Die Nummern der Laute im Modell.
SOUNDS = {
    ";": 1, ":": 2, ",": 3, ".": 4, "!": 5, "?": 6, " ": 16, "A": 24, "I": 25, "O": 31, "Q": 33, "S": 35, "T": 36, "W": 39, "Y": 41,
    "ᵊ": 42, "a": 43, "b": 44, "d": 46, "e": 47, "f": 48, "h": 50, "i": 51, "j": 52, "k": 53, "l": 54, "m": 55, "n": 56, "o": 57,
    "p": 58, "s": 61, "t": 62, "u": 63, "v": 64, "w": 65, "z": 68, "ɑ": 69, "ɒ": 71, "æ": 72, "ɔ": 76, "ð": 81, "ʤ": 82, "ə": 83,
    "ɛ": 86, "ɜ": 87, "ɡ": 92, "ɪ": 102, "ŋ": 112, "θ": 119, "ɹ": 123, "ɾ": 125, "ʃ": 131, "ʧ": 133, "ʊ": 135, "ʌ": 138, "ʒ": 147,
    "ʔ": 148, "ˈ": 156, "ˌ": 157, "ː": 158, "ᵻ": 177,
}


def open_voice(folder):
    model = onnx.load(folder / "kokoro.onnx")
    # Das Modell weiß, wie lang jeder Laut wird, gibt es aber von sich aus nicht heraus.
    model.graph.output.append(onnx.helper.make_tensor_value_info("/encoder/Clip_output_0", onnx.TensorProto.FLOAT, None))
    session = onnxruntime.InferenceSession(model.SerializeToString())
    styles = np.fromfile(folder / f"{VOICE}.bin", np.float32).reshape(-1, 1, 256)

    def speak(spoken, speed):
        numbers = [SOUNDS[sound] for sound in spoken]
        wave, lengths = session.run(None, {
            "input_ids": np.array([[0, *numbers, 0]], np.int64), "style": styles[len(numbers)], "speed": np.array([speed], np.float32)})
        return wave.squeeze(), lengths.squeeze().astype(int)

    return speak


def timing(text, spoken, lengths):
    """Wörter und Laute mit Beginn und Ende in Millisekunden."""
    ends = np.cumsum(lengths) * STEP / RATE * 1000
    starts = np.concatenate([[0], ends[:-1]])
    sounds, spans, stress = [], [[]], None
    for index, sound in enumerate(spoken, 1):
        if sound == " ":
            spans.append([])
        elif sound in "ˈˌ":
            stress = (starts[index], sound == "ˈ")   # das Betonungszeichen hat eine eigene Dauer, sie gehört zum Laut danach
            spans[-1].append(index)
        else:
            begin, strong = stress or (starts[index], False)
            sounds.append([sound, round(begin), round(ends[index]), int(strong)])
            stress = None
            if sound not in ",.!?":
                spans[-1].append(index)
    words = text.split()
    assert len(words) == len(spans), text
    return [[word, round(starts[span[0]]), round(ends[span[-1]])] for word, span in zip(words, spans)], sounds


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    speak = open_voice(Path(sys.argv[1]))
    lines, voice = {}, []
    for scene, speed, text, spoken in SCRIPT:
        wave, lengths = speak(spoken, speed)
        words, sounds = timing(text, spoken, lengths)
        # Stille am Anfang und Ende weg, alle Zeiten gelten ab dem ersten Laut.
        first, last = max(0, words[0][1] - 60), min(len(wave) / RATE * 1000, words[-1][2] + 160)
        wave = wave[int(first / 1000 * RATE):int(last / 1000 * RATE)].copy()
        edge = int(0.02 * RATE)
        wave[:edge] *= np.linspace(0, 1, edge)
        wave[-4 * edge:] *= np.linspace(1, 0, 4 * edge)
        shift = lambda entries: [[name, start - round(first), end - round(first), *rest] for name, start, end, *rest in entries]
        lines[scene] = {"text": text, "from": round(sum(map(len, voice)) / RATE * 1000), "length": round(len(wave) / RATE * 1000),
                        "words": shift(words), "sounds": shift(sounds)}
        voice += [wave / np.sqrt(np.mean(wave ** 2)) * 0.09, np.zeros(int(PAUSE * RATE))]
        print(f"{scene:10} {len(wave) / RATE:5.2f} s  {text}")

    sound = np.concatenate(voice)
    pcm = (np.clip(sound, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                    "-c:a", "libopus", "-b:a", "96k", "-map_metadata", "-1", str(HERE / "narration.ogg")], input=pcm, check=True)
    rows = ",\n".join(f"  {scene}: {json.dumps(line, ensure_ascii=False, separators=(',', ':'))}" for scene, line in lines.items())
    (HERE / "narration.js").write_text(
        "// Erzeugt von ../make_narration.py: was sie sagt, mit Beginn und Ende jedes Wortes und jedes Lauts in Millisekunden.\n"
        f"const NARRATION = {{\n{rows},\n}};\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
