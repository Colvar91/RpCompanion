using System.Text;
using RpCompanion.Localization;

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

    /// <summary>
    /// Die übrigen Schreibweisen der Befehle mit dem englischen Namen dazu, etwa "/sagen" für
    /// "/say". Kommt beim Start aus den Spieldaten.
    /// </summary>
    public static IReadOnlyDictionary<string, string> LocalNames { get; set; } = new Dictionary<string, string>();

    /// <summary>Der Befehl in der Schreibweise, die RP Companion kennt; unbekannte bleiben.</summary>
    public static string Canonical(string name)
    {
        name = name.ToLowerInvariant();
        return ChatCommands.Contains(name) ? name : LocalNames.GetValueOrDefault(name, name);
    }

    /// <summary>Ein Befehl, nach dem frei geschriebener Text folgt, etwa /sagen.</summary>
    public static bool IsChatCommand(string name) =>
        Canonical(name) is var command && (ChatCommands.Contains(command) || command is "/r" or "/reply");

    /// <summary>
    /// Was zwischen zwei Teilen stand: ein Leerzeichen, außer zwischen japanischen oder
    /// chinesischen Zeichen. Dort schneidet <see cref="Split"/> ohne eines.
    /// </summary>
    public static string Gap(string before, string after) =>
        before.Length > 0 && after.Length > 0 && IsCjk(before[^1]) && IsCjk(after[0]) ? string.Empty : " ";

    /// <summary>Setzt geteilte Texte wieder zusammen, wie sie vor dem Teilen waren.</summary>
    public static string Rejoin(IEnumerable<string> parts)
    {
        var text = new StringBuilder();
        string? previous = null;
        foreach (var part in parts)
        {
            if (previous is not null)
                text.Append(Gap(previous, part));

            text.Append(part);
            previous = part;
        }

        return text.ToString();
    }

    // Satzzeichen, Kana, Kanji und Vollbreitenformen: geschrieben ohne Leerzeichen.
    private static bool IsCjk(char c) =>
        c is >= '\u3000' and <= '\u30FF' or >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF' or >= '\uFF00' and <= '\uFFEF';

    public static SplitResult Split(string text)
    {
        if (text.Length > MaxInputChars)
            return Fail(L.TooLong(MaxInputChars));

        var (name, prefix, body) = Parse(text);

        // Was ohnehin passt, geht unverändert raus, auch bei beliebigen Befehlen.
        if (body.Length <= PartChars && Bytes(text) <= MaxBytes)
            return new SplitResult([new OutgoingPart(text, body)], prefix, null);

        if (name.Length > 0 && !ChatCommands.Contains(name))
            return Fail(L.CommandCannotSplit(prefix.TrimEnd()));

        // Das Ziel könnte sich zwischen zwei Teilen ändern.
        if (name is "/r" or "/reply" || (TellCommands.Contains(name) && prefix.Contains('<')))
            return Fail(L.LongTellNeedsName);

        body = body.Trim();
        var byteBudget = MaxBytes - Bytes(prefix);
        var parts = new List<OutgoingPart>();
        var position = 0;

        while (position < body.Length)
        {
            var cut = FindCut(body, position, byteBudget);
            if (cut <= position)
                return Fail(L.CannotSplit);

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
            return (Canonical(text), text, string.Empty);

        var name = Canonical(text[..space]);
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

        // Am liebsten an einem Satzende, aber nur, solange der Teil "voll" bleibt: Sonst
        // setzt RP Companion die Teile beim Empfänger nicht wieder zusammen.
        var shortest = ShortestFullCut(body, position, limit);
        for (var cut = limit; cut > shortest; cut--)
        {
            if (IsSentenceBreak(body, cut) && !PhraseBook.IsInside(body, cut))
                return cut;
        }

        // Sonst am letzten Leerzeichen.
        for (var cut = limit; cut > position; cut--)
        {
            if (body[cut] == ' ' && !PhraseBook.IsInside(body, cut))
                return cut;
        }

        // Ein übersetzter Begriff bleibt ganz, auch ohne Leerzeichen davor.
        if (PhraseBook.IsInside(body, limit) && body.LastIndexOf(PhraseBook.Open, limit - 1) is var open && open > position)
            return open;

        // Ein überlanges Wort wird hart getrennt, aber nie innerhalb eines Zeichenpaars.
        return char.IsLowSurrogate(body[limit]) ? limit - 1 : limit;
    }

    // Satzzeichen und was nach ihnen eine Rede oder Handlung schließt.
    private const string SentenceEnds = ".!?…。！？";
    private const string Closers = "\"“”»«*>)]」』";

    // Etwas Abstand zu den Schwellen des Zusammensetzens.
    private const int CharsMargin = 10;
    private const int BytesMargin = 20;

    /// <summary>Hier endet ein Satz: nach Satzzeichen und Leerzeichen, im Japanischen auch ohne.</summary>
    private static bool IsSentenceBreak(string body, int cut)
    {
        if (cut < 1 || cut >= body.Length)
            return false;

        if (body[cut] == ' ')
            return EndsSentence(body, cut - 1);

        // Japanisch kennt keine Leerzeichen; geschnitten wird direkt nach dem Satzende.
        return body[cut - 1] is '。' or '！' or '？' or '」' or '』' && EndsSentence(body, cut - 1);
    }

    private static bool EndsSentence(string body, int index)
    {
        var c = body[index];
        if (SentenceEnds.Contains(c))
            return true;

        // "Halt!" oder *nickt.* – nur wenn davor ein Satz endet, sonst ginge es mitten im Satz weiter.
        return Closers.Contains(c) && index > 0 && SentenceEnds.Contains(body[index - 1]);
    }

    /// <summary>Ab hier ist ein Teil lang genug, um beim Empfänger als Fortsetzung erkannt zu werden.</summary>
    private static int ShortestFullCut(string body, int position, int limit)
    {
        var bytes = 0;
        for (var i = position; i < limit;)
        {
            if (i - position >= MessageMerger.FullPartChars + CharsMargin || bytes >= MessageMerger.FullPartBytes + BytesMargin)
                return i;

            Rune.DecodeFromUtf16(body.AsSpan(i), out var rune, out var used);
            bytes += rune.Utf8SequenceLength;
            i += used;
        }

        return limit;
    }

    private static int Bytes(string text) => Encoding.UTF8.GetByteCount(text);
}
