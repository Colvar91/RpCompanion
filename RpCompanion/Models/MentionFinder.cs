namespace RpCompanion.Models;

/// <summary>Erkennt, ob in einem Text der eigene Name fällt.</summary>
public static class MentionFinder
{
    // Kürzere Namensteile träfen zu oft normale Wörter.
    private const int ShortestPart = 3;

    /// <summary>Voller Name, Vor- und Nachname sowie selbst eingetragene Namen.</summary>
    /// <param name="extra">Mit Komma getrennt, etwa der Name der RP-Figur.</param>
    public static IReadOnlyList<string> NamesFor(string characterName, string extra)
    {
        var parts = characterName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part.Length >= ShortestPart);
        var own = extra.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return [.. new[] { characterName }.Concat(parts).Concat(own)
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Als ganzes Wort, auch mit Genitiv-s ("Arias" oder "Aria's").</summary>
    public static bool Mentions(string text, IReadOnlyList<string> names)
    {
        foreach (var name in names)
        {
            for (var at = text.IndexOf(name, StringComparison.OrdinalIgnoreCase);
                 at >= 0;
                 at = text.IndexOf(name, at + 1, StringComparison.OrdinalIgnoreCase))
            {
                var end = at + name.Length;
                if (!IsWordCharacter(text, at - 1)
                    && (!IsWordCharacter(text, end)
                        || (char.ToLowerInvariant(text[end]) == 's' && !IsWordCharacter(text, end + 1))))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsWordCharacter(string text, int index) =>
        index >= 0 && index < text.Length && char.IsLetterOrDigit(text[index]);
}
