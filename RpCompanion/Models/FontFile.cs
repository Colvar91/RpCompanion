using System.Buffers.Binary;

namespace RpCompanion.Models;

/// <summary>Was wir von einer Schriftdatei (TrueType oder OpenType) wissen müssen, um sie passend zu laden.</summary>
public sealed class FontFile
{
    // Nur wenn die Datei es nicht verrät; so hoch sind die Kleinbuchstaben üblicher Schriften.
    private const float UsualLowercase = 0.52f;

    /// <summary>Höhe einer Zeile, gemessen an der Schriftgröße. Danach bestellt ImGui.</summary>
    public float LineHeight { get; }

    /// <summary>Höhe der Kleinbuchstaben ohne Ober- und Unterlänge, gemessen an der Schriftgröße.</summary>
    public float LowercaseHeight { get; }

    /// <summary>Zeichen, die sie selbst hat; leer, wenn die Datei sie anders ablegt als üblich.</summary>
    public IReadOnlySet<char> Characters { get; }

    public FontFile(ReadOnlySpan<byte> data)
    {
        var unitsPerEm = UInt16(Table(data, "head"u8), 18);
        var lines = Table(data, "hhea"u8);
        var ascent = Int16(lines, 4);
        var descent = Int16(lines, 6);
        if (unitsPerEm == 0 || ascent <= descent)
            throw new InvalidDataException("Die Schriftdatei nennt keine brauchbare Zeilenhöhe.");

        LineHeight = (ascent - descent) / (float)unitsPerEm;

        // Erst ab Version 2 steht die Höhe der Kleinbuchstaben dabei.
        var style = Table(data, "OS/2"u8);
        var lowercase = UInt16(style, 0) >= 2 ? Int16(style, 86) / (float)unitsPerEm : 0f;
        LowercaseHeight = lowercase is > 0.3f and < 0.8f ? lowercase : UsualLowercase;
        Characters = ReadCharacters(Table(data, "cmap"u8));
    }

    private static HashSet<char> ReadCharacters(ReadOnlySpan<byte> table)
    {
        const int unicode = 0;
        const int windows = 3;
        const int segments = 4;

        for (var i = 0; i < UInt16(table, 2); i++)
        {
            var entry = table[(4 + (i * 8))..];
            var map = table[Offset(entry, 4)..];
            if (UInt16(entry, 0) is unicode or windows && UInt16(map, 0) == segments)
                return ReadSegments(map);
        }

        return [];
    }

    // Jeder Abschnitt nennt erstes und letztes Zeichen; nicht jedes dazwischen muss es geben.
    private static HashSet<char> ReadSegments(ReadOnlySpan<byte> map)
    {
        var characters = new HashSet<char>();
        int size = UInt16(map, 6);
        for (var at = 0; at < size; at += 2)
        {
            int last = UInt16(map, 14 + at);
            int first = UInt16(map, 16 + size + at);
            int shift = UInt16(map, 16 + (2 * size) + at);
            var rangeAt = 16 + (3 * size) + at;
            int range = UInt16(map, rangeAt);

            for (var c = first; c <= last && c != 0xFFFF; c++)
            {
                var glyph = range == 0
                    ? (c + shift) & 0xFFFF
                    : UInt16(map, rangeAt + range + (2 * (c - first)));
                if (glyph != 0)
                    characters.Add((char)c);
            }
        }

        return characters;
    }

    private static ReadOnlySpan<byte> Table(ReadOnlySpan<byte> data, ReadOnlySpan<byte> name)
    {
        const int header = 12;
        const int entry = 16;
        for (var i = 0; i < UInt16(data, 4); i++)
        {
            var record = data[(header + (i * entry))..];
            if (record.StartsWith(name))
                return data[Offset(record, 8)..];
        }

        throw new InvalidDataException("Der Schriftdatei fehlt eine Tabelle.");
    }

    private static ushort UInt16(ReadOnlySpan<byte> data, int at) => BinaryPrimitives.ReadUInt16BigEndian(data[at..]);

    private static short Int16(ReadOnlySpan<byte> data, int at) => BinaryPrimitives.ReadInt16BigEndian(data[at..]);

    private static int Offset(ReadOnlySpan<byte> data, int at) =>
        checked((int)BinaryPrimitives.ReadUInt32BigEndian(data[at..]));
}
