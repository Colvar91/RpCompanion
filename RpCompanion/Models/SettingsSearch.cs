using System.Globalization;

namespace RpCompanion.Models;

/// <summary>Die Suche in den Einstellungen.</summary>
public static class SettingsSearch
{
    // Auch "ubersetz" findet "Übersetz…", und in Japanisch ist die Schreibweise gleich.
    private const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace
        | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

    /// <summary>Jedes gesuchte Wort kommt in einem der Texte vor. Ohne Suche passt alles.</summary>
    public static bool Matches(string search, params ReadOnlySpan<string?> texts)
    {
        foreach (var word in search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var found = false;
            foreach (var text in texts)
                found |= text is not null && CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, word, Loose) >= 0;

            if (!found)
                return false;
        }

        return true;
    }
}
