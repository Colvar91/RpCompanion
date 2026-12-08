namespace RpCompanion.Models;

/// <summary>Platzhalter wie &lt;item&gt;, die das Spiel beim Senden selbst ersetzt.</summary>
public static class GamePlaceholders
{
    // Diese fügt das Spiel ein, wenn man etwas verlinkt.
    private static readonly string[] Links = ["<item>", "<flag>", "<quest>", "<status>", "<pfinder>"];

    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "item", "flag", "quest", "status", "pfinder", "pos",
        "t", "tt", "t2t", "me", "r", "f", "mo", "lt", "le", "la", "pet",
        "0", "1", "2", "3", "4", "5", "6", "7", "8",
        "target", "focus", "mouse", "reply", "attack", "bind", "ignore",
        "hp", "hpp", "mp", "mpp", "job",
    };

    public static bool ContainsLink(string text) =>
        Links.Any(link => text.Contains(link, StringComparison.OrdinalIgnoreCase));

    /// <param name="name">Der Text zwischen den spitzen Klammern.</param>
    public static bool IsPlaceholder(string name) =>
        Names.Contains(name)
        || name.StartsWith("se.", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("wait.", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Übernimmt, was das Spiel in sein Eingabefeld geschrieben hat. Ein Befehl mit Ziel
    /// ("/tell Name ") kommt vor den Entwurf, ein angefangener Befehl ("/") ersetzt ihn.
    /// </summary>
    public static string Insert(string draft, string inserted)
    {
        if (!inserted.StartsWith('/'))
            return Append(draft, inserted);

        return inserted.EndsWith(' ') && !draft.StartsWith('/') ? inserted + draft : inserted;
    }

    /// <summary>Hängt Eingefügtes an den Entwurf an, mit genau einem Leerzeichen dazwischen.</summary>
    public static string Append(string draft, string inserted) =>
        draft.Length == 0 || draft.EndsWith(' ') ? draft + inserted : $"{draft} {inserted}";
}
