namespace RpCompanion.Models;

/// <summary>
/// Erkennt einen gesendeten Teil im Chat am Text wieder, unabhängig davon, wie das Spiel
/// den Absender schreibt (etwa mit Gruppennummer davor).
/// </summary>
public static class PartEcho
{
    public static bool Matches(string received, string sent)
    {
        var a = Normalize(received);
        return a.Length > 0 && a == Normalize(sent);
    }

    // Das Spiel kann Leerzeichen am Rand und doppelte Leerzeichen anders setzen. Übersetzte
    // Begriffe kommen mit Leerzeichen innerhalb ihrer Klammern zurück.
    private static string Normalize(string text) =>
        string.Join(' ', text.Replace(PhraseBook.Open, ' ').Replace(PhraseBook.Close, ' ')
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
