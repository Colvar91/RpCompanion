using System.Text.RegularExpressions;

namespace RpCompanion.Models;

/// <summary>
/// Zeichen, mit denen der Spielchat nichts anfangen kann und die in keinem Textfeld stehen bleiben:
/// Emojis und was von ihnen übrig ist, dazu unsichtbare aus Webseiten und Textprogrammen.
/// <para>
/// Emojis und seltene Schriftzeichen bestehen in UTF-16 aus zwei Hälften. Die Eingabehilfe von
/// Dalamud legt beide einzeln in ein Textfeld, und ImGui macht daraus je drei Bytes, die kein
/// gültiges UTF-8 sind. Beim Einfügen setzt ImGui stattdessen ein Ersatzzeichen.
/// </para>
/// </summary>
public static partial class StrayCharacters
{
    /// <summary>So viele Bytes belegt jedes davon in einem Textfeld.</summary>
    public const int Size = 3;

    /// <summary>Die Stelle des letzten, sonst -1.</summary>
    /// <param name="text">Der Inhalt eines Textfelds.</param>
    public static int LastIn(ReadOnlySpan<byte> text)
    {
        for (var i = text.Length - Size; i >= 0; i--)
        {
            if (IsStray(text[i], text[i + 1], text[i + 2]))
                return i;
        }

        return -1;
    }

    /// <summary>Der Text ohne sie, sobald er wieder eine Zeichenkette ist.</summary>
    public static string Clean(string text) => Stray().Replace(text, string.Empty);

    private static bool IsStray(byte first, byte second, byte third) => (first, second, third) switch
    {
        // Eine Hälfte, U+D800 bis U+DFFF; die Zeichen davor beginnen auch mit ED, dann folgt aber 80 bis 9F.
        (0xED, >= 0xA0, _) => true,
        // U+200B bis U+200F: ohne Breite, Verbinder in Emojis, Schreibrichtung.
        (0xE2, 0x80, >= 0x8B and <= 0x8F) => true,
        // U+FE00 bis U+FE0F: wählt zwischen Schrift- und Emoji-Gestalt.
        (0xEF, 0xB8, <= 0x8F) => true,
        // U+FEFF steht unsichtbar am Anfang mancher Dateien.
        (0xEF, 0xBB, 0xBF) => true,
        // U+FFFD ist das Ersatzzeichen, U+FFFE und U+FFFF sind gar keine Zeichen.
        (0xEF, 0xBF, >= 0xBD) => true,
        _ => false,
    };

    [GeneratedRegex("[\u200B-\u200F\uFE00-\uFE0F\uFEFF\uFFFD-\uFFFF]")]
    private static partial Regex Stray();
}
