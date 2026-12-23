using System.Buffers.Binary;

namespace RpCompanion.Services;

/// <summary>
/// Findet Arial Narrow auf diesem PC. Mitliefern dürfen wir sie nicht, und Windows allein hat sie
/// nicht, sie kommt etwa mit Office. Wo sie fehlt, springt TeX Gyre Heros Condensed ein: frei und
/// mit fast denselben Breiten.
/// </summary>
/// <param name="substitute">Die mitgelieferte Schrift.</param>
/// <param name="folders">Wo installierte Schriften liegen.</param>
public sealed class NarrowFont(string substitute, IEnumerable<string> folders)
{
    private const string FileName = "ARIALN.TTF";

    /// <summary>Für alle Benutzer installierte Schriften und die nur für diesen.</summary>
    public static IEnumerable<string> WindowsFolders =>
    [
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts"),
    ];

    /// <summary>Welche Dateien der Reihe nach in Frage kommen.</summary>
    public IEnumerable<string> Candidates() =>
        folders
            .Where(folder => folder.Length > 0)
            .Select(folder => Path.Combine(folder, FileName))
            .Where(File.Exists)
            .Append(substitute);

    public bool IsSubstitute(string path) => path == substitute;

    /// <summary>
    /// Wie hoch eine Zeile dieser Schrift ist, gemessen an ihrer Schriftgröße. ImGui bestellt nach
    /// Zeilenhöhe, und die unterscheidet sich zwischen beiden, obwohl die Buchstaben gleich groß sind.
    /// </summary>
    public static float LineHeight(ReadOnlySpan<byte> font)
    {
        var unitsPerEm = BinaryPrimitives.ReadUInt16BigEndian(Table(font, "head"u8)[18..]);
        var metrics = Table(font, "hhea"u8);
        var ascent = BinaryPrimitives.ReadInt16BigEndian(metrics[4..]);
        var descent = BinaryPrimitives.ReadInt16BigEndian(metrics[6..]);
        if (unitsPerEm == 0 || ascent <= descent)
            throw new InvalidDataException("Die Schriftdatei nennt keine brauchbare Zeilenhöhe.");

        return (ascent - descent) / (float)unitsPerEm;
    }

    private static ReadOnlySpan<byte> Table(ReadOnlySpan<byte> font, ReadOnlySpan<byte> name)
    {
        const int header = 12;
        const int entry = 16;
        if (font.Length < header)
            throw new InvalidDataException("Keine Schriftdatei.");

        var count = BinaryPrimitives.ReadUInt16BigEndian(font[4..]);
        for (var at = header; at + entry <= font.Length && at < header + (count * entry); at += entry)
        {
            if (font.Slice(at, 4).SequenceEqual(name))
                return font[checked((int)BinaryPrimitives.ReadUInt32BigEndian(font[(at + 8)..]))..];
        }

        throw new InvalidDataException("Der Schriftdatei fehlt eine Tabelle.");
    }
}
