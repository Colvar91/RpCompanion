using System.Text;
using RpCompanion.Localization;

namespace RpCompanion.Models;

/// <summary>Eine zu sendende Teilnachricht.</summary>
/// <param name="Message">Was an das Spiel geht, samt Befehl.</param>
/// <param name="Source">Der darin enthaltene Teil des Originaltexts.</param>
public sealed record OutgoingPart(string Message, string Source)
{
    /// <summary>Wie der Teil im Chat erscheint: ohne Befehl, aber mit Fortsetzungszeichen.</summary>
    public string Shown { get; init; } = Source;

    /// <summary>Wo der Teil im eingegebenen Text beginnt.</summary>
    public int Start { get; init; }
}

/// <param name="Command">Befehl samt Ziel und Leerzeichen, der jeder Teilnachricht voransteht.</param>
/// <param name="Error">Grund, warum nicht gesendet werden kann, sonst null.</param>
public sealed record SplitResult(IReadOnlyList<OutgoingPart> Parts, string Command, string? Error);

/// <summary>
/// Teilt lange Nachrichten so, dass sich jeder Teil für sich liest, auch für Spieler ohne
/// das Plugin. Statt Teil für Teil zu raten, wird die Aufteilung als Ganzes gesucht, wie
/// beim Satz eines Buchs: so wenige Teile wie möglich, jeder Schnitt an einer guten Stelle
/// (siehe <see cref="BreakMap"/>), kein winziger Rest am Ende und jeder Teil lang genug,
/// dass <see cref="MessageMerger"/> beim Empfänger wieder einen Block daraus macht. Dem Text
/// wird nichts hinzugefügt, außer man wünscht sich ein <see cref="ContinuationMark"/>.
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
            "/fc", "/freecompany", "/n", "/novice", "/b", "/beginner", "/pt", "/pvpteam", "/e", "/echo",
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

    /// <summary>
    /// Was ab diesem Teil noch fehlt, genau wie geschrieben. Aus den Teilen selbst ginge das nicht:
    /// Ihnen sieht man nicht an, ob dazwischen ein Leerzeichen stand, zwei oder keines.
    /// </summary>
    public static string Rest(string text, string command, OutgoingPart from) => command + text[from.Start..];

    // Satzzeichen, Kana, Kanji und Vollbreitenformen: geschrieben ohne Leerzeichen.
    public static bool IsCjk(char c) =>
        c is >= '\u3000' and <= '\u30FF' or >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF' or >= '\uFF00' and <= '\uFFEF';

    /// <summary>
    /// So viele Zeichen stehen am Anfang des Textes, zwischen denen nicht geteilt wird: bis zum ersten
    /// Leerzeichen, im Japanischen nur bis zwischen zwei Schriftzeichen.
    /// </summary>
    public static int FirstWordLength(string text)
    {
        for (var i = 1; i < text.Length; i++)
        {
            if (EndsWord(text, i))
                return i;
        }

        return text.Length;
    }

    /// <summary>Ob ein Wort samt Leerzeichen noch hinter so viele Zeichen in dieselbe Nachricht passt.</summary>
    public static bool FitsBehind(int length, int word) => length + 1 + word <= PartChars;

    private static bool EndsWord(string text, int index) =>
        text[index] == ' ' || BreakMap.IsBetweenWords(text[index - 1], text[index]);

    public static SplitResult Split(string text, ContinuationMark mark = ContinuationMark.None)
    {
        if (text.Length > MaxInputChars)
            return Fail(L.TooLong(MaxInputChars));

        var (name, prefix, body) = Parse(text);

        // Was ohnehin passt, geht unverändert raus, auch bei beliebigen Befehlen.
        if (body.Length <= PartChars && Bytes(text) <= MaxBytes)
            return new SplitResult([new OutgoingPart(text, body) { Start = prefix.Length }], prefix, null);

        // Der Rand fällt beim Teilen weg. Dahinter kann ein Befehl stehen, der für alle Teile gilt.
        if (char.IsWhiteSpace(text[0]))
        {
            var margin = text.Length - text.TrimStart().Length;
            var result = Split(text[margin..], mark);
            return result with { Parts = [.. result.Parts.Select(part => part with { Start = part.Start + margin })] };
        }

        // Das Ziel könnte sich zwischen zwei Teilen ändern.
        if (name is "/r" or "/reply" || (TellCommands.Contains(name) && prefix.Contains('<')))
            return Fail(L.LongTellNeedsName);

        if (name.Length > 0 && !ChatCommands.Contains(name))
            return Fail(L.CommandCannotSplit(prefix.TrimEnd()));

        var offset = prefix.Length + (body.Length - body.TrimStart().Length);
        body = body.Trim();
        var budget = MaxBytes - Bytes(prefix);
        var map = BreakMap.Analyze(body);

        // Die Nummern brauchen mehr Platz, sobald es zehn Teile oder mehr werden. Geschätzt
        // wird vorab, damit lange Texte nicht zweimal gerechnet werden.
        var digits = mark == ContinuationMark.Numbered && body.Length > 9 * 200 ? 2 : 1;
        var afterCommand = prefix.Length > 0;
        var cuts = Plan(map, budget, mark, digits, afterCommand);
        if (mark == ContinuationMark.Numbered && digits == 1 && cuts is { Count: >= 10 })
            cuts = Plan(map, budget, mark, digits: 2, afterCommand);

        if (cuts is null)
            return Fail(L.CannotSplit);

        var parts = new List<OutgoingPart>(cuts.Count);
        for (var i = 0; i < cuts.Count; i++)
        {
            var (start, end) = cuts[i];
            var source = body[start..end];
            var shown = source + ContinuationMarks.For(mark, i + 1, cuts.Count);
            parts.Add(new OutgoingPart(prefix + shown, source) { Shown = shown, Start = offset + start });
        }

        return new SplitResult(parts, prefix, null);

        static SplitResult Fail(string error) => new([], string.Empty, error);
    }

    // Gewichte der Aufteilung, in denselben Einheiten wie die Schnitte in BreakMap.
    // Ein Teil mehr lohnt sich erst, wenn er etwa zwei Schnitte mitten im Satz erspart.
    private const int PartCost = 120;
    private const int UnmergedCost = 300;

    // Nur eine Nummer erkennt der Empfänger auch hinter kurzen Teilen, siehe ContinuationMarks.Announcing.
    private const int UnmergedNumberedCost = 60;
    private const int OnlyNewReceiversCost = 8;
    private const int EmptyRoomCost = 30;
    private const int RestChars = 60;
    private const double RestCostPerChar = 1.2;

    // Etwas Abstand zu den Schwellen des Zusammensetzens.
    private const int CharsMargin = 10;
    private const int BytesMargin = 20;

    /// <summary>
    /// Die beste Aufteilung als Folge von (Anfang, Ende) im Text, null wenn es keine gibt.
    /// Von hinten nach vorn wird für jede mögliche Anfangsstelle ausgerechnet, was der Rest
    /// ab dort mindestens kostet; jeder Teil reicht höchstens so weit, wie das Spiel erlaubt.
    /// </summary>
    /// <param name="afterCommand">
    /// Jeder Teil steht hinter einem Befehl wie "/em". Vorsorglich beginnt dann keiner mit einem
    /// Anführungszeichen: Befehle kennen Angaben in Anführungszeichen (<c>/ac "Name"</c>), und ob
    /// das Spiel bei <c>/em "Nein." Sprach er</c> alles sendet, ist nicht geprüft.
    /// </param>
    private static List<(int Start, int End)>? Plan(
        BreakMap map, int budget, ContinuationMark mark, int digits, bool afterCommand)
    {
        var text = map.Text;
        var n = text.Length;
        var bytes = PrefixBytes(text);
        var words = WordLengths(text);
        var (markChars, markBytes) = ContinuationMarks.Room(mark, last: false, digits);
        var (lastChars, lastBytes) = ContinuationMarks.Room(mark, last: true, digits);

        // best[s]: geringste Kosten für den Rest ab s; next[s]: wo dessen erster Teil endet.
        var best = new double[n + 1];
        var next = new int[n + 1];
        Array.Fill(best, double.PositiveInfinity);

        for (var start = n - 1; start >= 0; start--)
        {
            if (text[start] == ' ')
                continue;

            // Passt der Rest in einen Teil, ist mehr als einer nie besser.
            if (n - start + lastChars <= PartChars && bytes[n] - bytes[start] + lastBytes <= budget)
            {
                best[start] = PartCost + RestCost(n - start);
                next[start] = n;
                continue;
            }

            var room = Math.Min(PartChars - markChars, n - start - 1);
            for (var length = room; length >= 1; length--)
            {
                var cut = start + length;
                var partBytes = bytes[cut] - bytes[start];
                if (partBytes + markBytes > budget || map.Cost(cut) == BreakMap.Forbidden)
                    continue;

                var following = map.Resume(cut);
                var rest = best[following];
                if (double.IsPositiveInfinity(rest))
                    continue;

                // Ohne Befehl davor hielte das Spiel "// bin gleich wieder da" für einen.
                if (!afterCommand && text[following] == '/')
                    continue;

                if (afterCommand && text[following] == '"')
                    rest += BreakMap.LastResortCost;

                var roomLeft = FitsBehind(length + markChars, words[following]);
                var cost = map.Cost(cut) + PartCost + Fill(length, partBytes, budget - markBytes, mark, roomLeft) + rest;

                // Bei Gleichstand gewinnt der längere Teil: Er wurde zuerst geprüft.
                if (cost < best[start])
                {
                    best[start] = cost;
                    next[start] = cut;
                }
            }
        }

        if (double.IsPositiveInfinity(best[0]))
            return null;

        var cuts = new List<(int, int)>();
        for (var position = 0; position < n;)
        {
            var end = next[position];
            cuts.Add((position, end));
            position = end == n ? n : map.Resume(end);
        }

        return cuts;
    }

    /// <summary>
    /// Was ein Teil außer seinem Schnitt kostet: Zu kurz setzt ihn kein Empfänger mehr an
    /// den nächsten, ein wenig kürzer nur die neueren Versionen des Plugins. Leerer Platz
    /// kostet etwas, damit Teile voll werden, statt sich ohne Not zu vermehren.
    /// </summary>
    /// <param name="roomLeft">
    /// Ob das nächste Wort noch hineingepasst hätte. Vor einem langen Link erkennt der Empfänger
    /// auch hinter einem kurzen Teil, dass es weitergeht.
    /// </param>
    private static double Fill(int length, int partBytes, int budget, ContinuationMark mark, bool roomLeft)
    {
        var cost = 0d;
        if (length < MessageMerger.QuickPartChars + CharsMargin && partBytes < MessageMerger.QuickPartBytes + BytesMargin)
            cost += !roomLeft ? OnlyNewReceiversCost : mark == ContinuationMark.Numbered ? UnmergedNumberedCost : UnmergedCost;
        else if (length < MessageMerger.FullPartChars + CharsMargin && partBytes < MessageMerger.FullPartBytes + BytesMargin)
            cost += OnlyNewReceiversCost;

        var used = Math.Max(length / (double)PartChars, partBytes / (double)budget);
        return cost + EmptyRoomCost * (1 - used) * (1 - used);
    }

    /// <summary>Ein winziger letzter Teil wie "vorbei." liest sich ohne Plugin verloren.</summary>
    private static double RestCost(int length) =>
        length < RestChars ? (RestChars - length) * RestCostPerChar : 0;

    /// <summary>Für jede Stelle, was <see cref="FirstWordLength"/> für den Text ab dort wäre.</summary>
    private static int[] WordLengths(string text)
    {
        var lengths = new int[text.Length + 1];
        for (var i = text.Length - 1; i >= 0; i--)
            lengths[i] = i + 1 == text.Length || EndsWord(text, i + 1) ? 1 : 1 + lengths[i + 1];

        return lengths;
    }

    /// <summary>Bytes vor jeder Stelle; ein Zeichenpaar zählt ganz an seinem Anfang.</summary>
    private static int[] PrefixBytes(string text)
    {
        var bytes = new int[text.Length + 1];
        for (var i = 0; i < text.Length; i++)
        {
            var size = char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]) ? 4
                : char.IsLowSurrogate(text[i]) && i > 0 && char.IsHighSurrogate(text[i - 1]) ? 0
                : Encoding.UTF8.GetByteCount(text.AsSpan(i, 1));
            bytes[i + 1] = bytes[i] + size;
        }

        return bytes;
    }

    /// <summary>Wo hinter Befehl und Ziel der Text beginnt; am Ende, solange das Ziel noch nicht vollständig ist.</summary>
    public static int BodyStart(string text) => Parse(text).Prefix.Length;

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
            end = SkipSpaces(end);
            var words = end < text.Length && text[end] == '<' ? 1 : 2;
            for (var i = 0; i < words; i++)
            {
                var next = text.IndexOf(' ', SkipSpaces(end));
                end = next < 0 ? text.Length : next + 1;
            }
        }

        return (name, text[..end], text[end..]);

        int SkipSpaces(int at)
        {
            while (at < text.Length && text[at] == ' ')
                at++;

            return at;
        }
    }

    private static int Bytes(string text) => Encoding.UTF8.GetByteCount(text);
}
