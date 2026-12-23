namespace RpCompanion.Models;

/// <summary>Prüft, ob ein gefundener Name für sich steht oder nur Teil eines anderen Wortes ist.</summary>
public static class NameInText
{
    // Kurze Namen mit "s" wären sonst diese Wörter: "Al" steckt in "Als", "Da" in "Das".
    private static readonly HashSet<string> CommonWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "als", "aus", "bis", "das", "des", "eis", "ins", "los", "uns", "was",
        "gas", "has", "his", "its", "yes",
        "ils", "les", "mes", "nos", "pas", "ses", "tes", "vos",
    };

    /// <summary>
    /// Länge des Treffers als ganzes Wort, samt einem angehängten Genitiv-s ("Arias"). Null,
    /// wenn dort ein anderes Wort steht. Bei "Aria's" endet der Treffer vor dem Apostroph.
    /// </summary>
    public static int? Match(string text, int start, int length)
    {
        var end = start + length;
        if (Continues(text, start))
            return null;

        if (!Continues(text, end))
            return length;

        return text[end] is 's' or 'S' && !Continues(text, end + 1)
            && !CommonWords.Contains(text.Substring(start, length + 1))
                ? length + 1
                : null;
    }

    /// <summary>Ob ein Wort über diese Stelle hinweg weitergeht.</summary>
    private static bool Continues(string text, int at)
    {
        if (at <= 0 || at >= text.Length)
            return false;

        var (before, after) = (text[at - 1], text[at]);
        if (!char.IsLetterOrDigit(before) || !char.IsLetterOrDigit(after))
            return false;

        // Japanisch kommt ohne Leerzeichen aus: "Ariaさん", "アリアさん". Nur Katakana am Stück
        // sind sicher ein Wort, sonst steckte "アリア" auch in "マリアリア".
        return (IsKatakana(before) && IsKatakana(after))
            || !(MessageSplitter.IsCjk(before) || MessageSplitter.IsCjk(after));
    }

    private static bool IsKatakana(char c) => c is >= '\u30A0' and <= '\u30FF' or >= '\uFF66' and <= '\uFF9F';
}
