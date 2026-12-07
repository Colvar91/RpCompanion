using System.Text;

namespace RpCompanion.Models;

/// <summary>Eine zu sendende Teilnachricht.</summary>
/// <param name="Message">Was an das Spiel geht, samt Befehl.</param>
/// <param name="Source">Der darin enthaltene Teil des Originaltexts.</param>
public sealed record OutgoingPart(string Message, string Source);

/// <param name="Command">Befehl samt Ziel und Leerzeichen, der jeder Teilnachricht voransteht.</param>
/// <param name="Error">Grund, warum nicht gesendet werden kann, sonst null.</param>
public sealed record SplitResult(IReadOnlyList<OutgoingPart> Parts, string Command, string? Error);

/// <summary>
/// Teilt lange Nachrichten an Wortgrenzen, ohne dem Text etwas hinzuzufügen. Im
/// Chatverlauf setzt <see cref="MessageMerger"/> die Teile wieder zusammen.
/// </summary>
public static class MessageSplitter
{
    public const int MaxInputChars = 10000;
    public const int PartChars = 255;
    public const int MaxBytes = 500;

    private static readonly HashSet<string> TellCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "/t", "/tell",
    };

    // Nur Chatbefehle: Andere Befehle würden beim Teilen ihren Sinn verlieren.
    private static readonly HashSet<string> ChatCommands = new(
        [
            "/s", "/say", "/y", "/yell", "/sh", "/shout", "/p", "/party", "/a", "/alliance",
            "/fc", "/freecompany", "/n", "/novice", "/beginner", "/pt", "/pvpteam", "/e", "/echo",
            "/em", "/emote", "/me",
            .. TellCommands,
            .. Enumerable.Range(1, 8).SelectMany(i => new[]
            {
                $"/l{i}", $"/linkshell{i}", $"/cwl{i}", $"/cwlinkshell{i}",
            }),
        ],
        StringComparer.OrdinalIgnoreCase);

    public static SplitResult Split(string text)
    {
        if (text.Length > MaxInputChars)
            return Fail($"Höchstens {MaxInputChars} Zeichen.");

        var (name, prefix, body) = Parse(text);

        // Was ohnehin passt, geht unverändert raus, auch bei beliebigen Befehlen.
        if (body.Length <= PartChars && Bytes(text) <= MaxBytes)
            return new SplitResult([new OutgoingPart(text, body)], prefix, null);

        if (name.Length > 0 && !ChatCommands.Contains(name))
            return Fail($"Der Befehl {name} kann nicht auf mehrere Nachrichten verteilt werden.");

        // Das Ziel könnte sich zwischen zwei Teilen ändern.
        if (name is "/r" or "/reply" || (TellCommands.Contains(name) && prefix.Contains('<')))
            return Fail("Lange Flüsternachrichten bitte mit /tell Vorname Nachname@Welt senden.");

        body = body.Trim();
        var byteBudget = MaxBytes - Bytes(prefix);
        var parts = new List<OutgoingPart>();
        var position = 0;

        while (position < body.Length)
        {
            var cut = FindCut(body, position, byteBudget);
            if (cut <= position)
                return Fail("Die Nachricht lässt sich nicht aufteilen.");

            var source = body[position..cut].TrimEnd();
            parts.Add(new OutgoingPart(prefix + source, source));

            position = cut;
            while (position < body.Length && body[position] == ' ')
                position++;
        }

        return new SplitResult(parts, prefix, null);

        static SplitResult Fail(string error) => new([], string.Empty, error);
    }

    /// <summary>Trennt "/befehl [ziel] text" in Befehlsname, Vorspann und Text.</summary>
    private static (string Name, string Prefix, string Body) Parse(string text)
    {
        if (!text.StartsWith('/'))
            return (string.Empty, string.Empty, text);

        var space = text.IndexOf(' ');
        if (space < 0)
            return (text.ToLowerInvariant(), text, string.Empty);

        var name = text[..space].ToLowerInvariant();
        var end = space + 1;

        if (TellCommands.Contains(name))
        {
            // Platzhalter wie <t> sind ein Wort, Spielernamen immer zwei.
            var words = end < text.Length && text[end] == '<' ? 1 : 2;
            for (var i = 0; i < words; i++)
            {
                var next = text.IndexOf(' ', end);
                end = next < 0 ? text.Length : next + 1;
            }
        }

        return (name, text[..end], text[end..]);
    }

    /// <summary>Ende des nächsten Teils ab <paramref name="position"/>.</summary>
    private static int FindCut(string body, int position, int byteBudget)
    {
        var limit = Math.Min(body.Length, position + PartChars);
        while (limit > position && Bytes(body[position..limit]) > byteBudget)
            limit--;

        if (limit == body.Length)
            return limit;

        // Am liebsten am letzten Leerzeichen.
        for (var cut = limit; cut > position; cut--)
        {
            if (body[cut] == ' ')
                return cut;
        }

        // Ein überlanges Wort wird hart getrennt, aber nie innerhalb eines Zeichenpaars.
        return char.IsLowSurrogate(body[limit]) ? limit - 1 : limit;
    }

    private static int Bytes(string text) => Encoding.UTF8.GetByteCount(text);
}
