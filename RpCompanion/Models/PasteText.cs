using System.Text;
using System.Text.RegularExpressions;

namespace RpCompanion.Models;

/// <summary>
/// Macht Eingefügtes aus Discord, Textprogrammen und Webseiten tauglich für den Spielchat. Das
/// Eingabefeld ließe Umbrüche und Tabulatoren einfach weg und klebte Wörter zusammen, und aus
/// Emojis machte es Ersatzzeichen.
/// </summary>
public static partial class PasteText
{
    /// <summary>Eine Zeile ohne Emojis und unsichtbare Zeichen; was schon passt, bleibt unverändert.</summary>
    public static string Flatten(string text)
    {
        if (LineBreaks().IsMatch(text))
            text = LineBreaks().Replace(text, " ").Trim();

        var line = Spaces().Replace(text, " ");
        line = Unusable().Replace(line, match => Gap(line, match));

        // Manche Programme legen "ä" als "a" mit eigenen Pünktchen ab; das Spiel zeigte beides einzeln.
        return Accents().IsMatch(line) ? line.NormalizedTo(NormalizationForm.FormC) : line;
    }

    /// <summary>Was an der Stelle bleibt: höchstens ein Leerzeichen, und nur zwischen zwei Wörtern.</summary>
    private static string Gap(string text, Match match)
    {
        var end = match.Index + match.Length;
        if (match.Index == 0 || end == text.Length || ".,!?;:…)".Contains(text[end]))
            return string.Empty;

        // "Hallo😀Welt": Ohne Leerzeichen trennte nur das Emoji die Wörter.
        var spaced = match.Value[0] == ' ' || match.Value[^1] == ' '
            || (match.Value.Any(char.IsSurrogate) && IsLatin(text[match.Index - 1]) && IsLatin(text[end]));
        return spaced ? " " : string.Empty;
    }

    private static bool IsLatin(char letter) => char.IsLetterOrDigit(letter) && letter < 0x250;

    // Emojis, weiche Trennzeichen, Steuerzeichen, Zeichen ohne Breite und für die Schreibrichtung,
    // dazu, was in Unicode gar kein Zeichen ist.
    private const string Signs =
        @"[\0-\x1F\x7F-\x9F\u00AD\u200B-\u200F\u202A-\u202E\u2060-\u206F\u20E3\uD800-\uDFFF\uFDD0-\uFDEF\uFE00-\uFE0F\uFEFF\uFFFD-\uFFFF]";

    // Umbrüche samt Leerraum davor und danach.
    [GeneratedRegex(@"\s*[\r\n\v\f\u0085\u2028\u2029]+\s*")]
    private static partial Regex LineBreaks();

    // Tabulatoren, geschützte und schmale Leerzeichen; nicht das breite aus dem Japanischen.
    [GeneratedRegex(@"\t+|[\u00A0\u1680\u2000-\u200A\u202F\u205F]")]
    private static partial Regex Spaces();

    // Eines oder mehrere der Zeichen, samt Leerzeichen darum.
    [GeneratedRegex($" ?{Signs}+(?: {Signs}+)* ?")]
    private static partial Regex Unusable();

    [GeneratedRegex(@"[\u0300-\u036F]")]
    private static partial Regex Accents();
}
