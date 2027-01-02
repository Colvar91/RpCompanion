using System.Globalization;
using System.Text;

namespace RpCompanion.Models;

/// <summary>Nennt die Zeichen einer Nachricht, die der Spielchat nicht zulässt.</summary>
public static class RefusedCharacters
{
    private const int MaxShown = 5;

    /// <summary>Was in <paramref name="text"/> steht, in <paramref name="allowed"/> aber fehlt, jedes einmal.</summary>
    /// <param name="allowed">Der Text, wie ihn das Spiel übrig ließ.</param>
    public static IReadOnlyList<string> Between(string text, string allowed)
    {
        if (text == allowed)
            return [];

        var refused = new List<string>();
        var left = allowed.AsSpan();
        foreach (var rune in text.EnumerateRunes())
        {
            var sign = rune.ToString();
            if (left.StartsWith(sign))
                left = left[sign.Length..];
            else if (!refused.Contains(sign))
                refused.Add(sign);
        }

        // Anders verändert als erwartet; dann steht wenigstens fest, dass es so nicht rausgeht.
        return refused.Count > 0 ? refused : ["…"];
    }

    /// <summary>Für die Meldung unter der Eingabe; Unsichtbares mit seiner Nummer.</summary>
    public static string Describe(IReadOnlyCollection<string> refused) =>
        string.Join("  ", refused.Take(MaxShown).Select(Show)) + (refused.Count > MaxShown ? " …" : string.Empty);

    private static string Show(string sign)
    {
        var rune = sign.EnumerateRunes().First();
        return Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpaceSeparator or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
            ? $"U+{rune.Value:X4}"
            : sign;
    }
}
