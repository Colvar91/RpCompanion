"""Baut das deutsche Wörterbuch der Rechtschreibhilfe: RpCompanion/words/deutsch.bin.

    python tools/make_words.py <words> <de_full.txt>

words        https://github.com/enz/german-wordlist (CC0)
de_full.txt  https://github.com/hermitdave/FrequencyWords, content/2018/de (CC BY-SA 4.0)

Dazu kommen die Listen in tools/words. Gelesen wird die Datei von Models/GermanWords.cs.

Aufbau, alles Little Endian: "RPW1", Zahl der Buchstaben (uint16), die Buchstaben (je uint16),
Zahl der Kanten (uint32), die Kanten (je uint32), Zahl der Wörter (uint32), je Wort ein Byte,
dann bis zum Ende als UTF-8 die Wörter aus wrong.txt, je Zeile "falsch" oder "falsch=richtig".
Die Wörter bilden einen gerichteten Graphen, in dem sich gleiche Anfänge und gleiche Enden
Platz teilen. Eine Kante: Ziel (23 Bit), letzte Kante des Knotens (1), Wort zu Ende (1),
Buchstabe (7). Ein Knoten ist die Nummer seiner ersten Kante, 0 hat keine. Knoten 1 ist der Anfang.
Das Byte je Wort, in der Reihenfolge der Buchstaben: wie häufig es ist (Bits 0 bis 4, als
Zweierlogarithmus) und ob es nie vorgeschlagen wird (Bit 7).
"""

import re
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LISTS = ROOT / "tools" / "words"
TARGET = ROOT / "RpCompanion" / "words" / "deutsch.bin"

# Seltener kommt ein Name kaum vor, und darunter häufen sich Tippfehler.
RARE_NAME = 150
NEVER = 0x80

# In Filmen kommen Chocobos selten vor, im Chat nicht: So häufig zählt ein Wort aus chat.txt mindestens.
CHAT_RANK = 9


def main():
    sys.setrecursionlimit(10000)
    words = {line.strip() for line in open(sys.argv[1], encoding="utf-8")} - {""}
    counts = {}
    for line in open(sys.argv[2], encoding="utf-8"):
        word, count = line.split()
        counts[word] = int(count)

    flags = dict.fromkeys(words, 0)
    for name in names(words, counts):
        flags[name] = NEVER

    chat = set()
    for entry in read("chat.txt"):
        if not entry.startswith("-"):
            chat.add(entry)
        flags.setdefault(entry.lstrip("-"), NEVER if entry.startswith("-") else 0)

    for entry in read("block.txt"):
        for spelling in (entry, entry.lower()):
            if spelling in flags:
                flags[spelling] = NEVER

    wrong = {}
    for entry in read("wrong.txt"):
        word, _, right = entry.partition("=")
        wrong[word] = right.replace("_", " ")
        flags.pop(word, None)

    write(flags, counts, wrong, chat)


def read(name):
    lines = (LISTS / name).read_text(encoding="utf-8").splitlines()
    return [word for line in lines if not line.startswith("#") for word in line.split()]


def names(words, counts):
    """Namen und Orte, die im Duden fehlen: häufig, und nicht bloß ein bekanntes Wort mit Fehler."""
    lower = {word.lower() for word in words}
    for word, count in counts.items():
        if count < RARE_NAME or word in lower or not re.fullmatch("[a-zäöüß]{3,}", word):
            continue

        # Alte Rechtschreibung, "l" statt "I" aus der Texterkennung, zusammengeschriebene Wörter.
        if word.replace("ß", "ss") in lower or word.replace("ss", "ß") in lower or "i" + word[1:] in lower:
            continue
        if any(word[:cut] in lower and word[cut:] in lower for cut in range(3, len(word) - 2)):
            continue
        if max((counts.get(other, 0) for other in neighbours(word) if other in lower), default=0) > 8 * count:
            continue

        yield word.capitalize()


def neighbours(word):
    for cut in range(len(word) + 1):
        left, right = word[:cut], word[cut:]
        if right:
            yield left + right[1:]
        if len(right) > 1:
            yield left + right[1] + right[0] + right[2:]
        for letter in "abcdefghijklmnopqrstuvwxyzäöüß":
            yield left + letter + right
            if right:
                yield left + letter + right[1:]


def write(flags, counts, wrong, chat):
    words = sorted(flags)
    letters = sorted({letter for word in words for letter in word})
    number = {letter: index for index, letter in enumerate(letters)}
    if len(letters) > 128:
        sys.exit("Zu viele verschiedene Buchstaben.")

    edges = build(words, number)
    ranks = bytes(
        max(min(31, counts.get(word.lower(), 0).bit_length()), CHAT_RANK if word in chat else 0) | flags[word]
        for word in words)
    TARGET.parent.mkdir(exist_ok=True)
    with open(TARGET, "wb") as file:
        file.write(b"RPW1")
        file.write(struct.pack("<H", len(letters)))
        file.write(struct.pack(f"<{len(letters)}H", *map(ord, letters)))
        file.write(struct.pack("<I", len(edges)))
        file.write(struct.pack(f"<{len(edges)}I", *edges))
        file.write(struct.pack("<I", len(words)))
        file.write(ranks)
        file.write("\n".join(f"{word}={right}" if right else word for word, right in wrong.items()).encode())

    print(f"{len(words)} Wörter, {len(edges)} Kanten, {TARGET.stat().st_size // 1024} KB")


def build(words, number):
    """Sortierte Wörter zu einem kleinsten Graphen, nach Daciuk und anderen (2000)."""
    known = {}
    # Ein Knoten ist eine Liste aus [Buchstabe, Wort zu Ende, Kind].
    root = []
    path = [root]
    previous = ""

    def settle(depth):
        while len(path) > depth + 1:
            node = path.pop()
            key = tuple((letter, final, id(child)) for letter, final, child in node)
            path[-1][-1][2] = known.setdefault(key, node) if node else None

    for word in words:
        common = 0
        while common < min(len(word), len(previous)) and word[common] == previous[common]:
            common += 1
        settle(common)
        for letter in word[common:]:
            node = []
            path[-1].append([number[letter], False, node])
            path.append(node)
        path[-2][-1][1] = True
        previous = word
    settle(0)

    # Erst die Plätze vergeben, dann schreiben. Kante 0 bleibt frei, das Ziel 0 heißt "zu Ende".
    place, order, size = {id(root): 1}, [root], 1 + len(root)
    for node in order:
        for _, _, child in node:
            if child is not None and id(child) not in place:
                place[id(child)] = size
                size += len(child)
                order.append(child)
    if size >= 1 << 23:
        sys.exit("Zu viele Kanten.")

    edges = [0] * size
    for node in order:
        for index, (letter, final, child) in enumerate(node):
            target = place[id(child)] if child is not None else 0
            edges[place[id(node)] + index] = (
                target << 9 | (index == len(node) - 1) << 8 | final << 7 | letter)
    return edges


if __name__ == "__main__":
    main()
