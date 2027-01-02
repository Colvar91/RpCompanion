namespace RpCompanion.Models;

/// <summary>
/// Emojis und seltene Schriftzeichen bestehen in UTF-16 aus zwei Hälften. Die Eingabehilfe von
/// Dalamud legt beide einzeln in ein Textfeld, und ImGui macht daraus je drei Bytes, die kein
/// gültiges UTF-8 sind. Das Spiel könnte solche Zeichen ohnehin nicht darstellen.
/// </summary>
public static class Utf16Halves
{
    /// <summary>So viele Bytes belegt eine Hälfte.</summary>
    public const int Size = 3;

    /// <summary>Die Stelle der letzten Hälfte, sonst -1.</summary>
    public static int LastIn(ReadOnlySpan<byte> text)
    {
        for (var i = text.Length - Size; i >= 0; i--)
        {
            // U+D800 bis U+DFFF; die Zeichen davor beginnen auch mit ED, dann folgt aber 80 bis 9F.
            if (text[i] == 0xED && text[i + 1] >= 0xA0)
                return i;
        }

        return -1;
    }

    /// <summary>Der Text ohne die Ersatzzeichen, zu denen Hälften in einer Zeichenkette werden.</summary>
    public static string Clean(string text) => text.Replace("\uFFFD", string.Empty);
}
