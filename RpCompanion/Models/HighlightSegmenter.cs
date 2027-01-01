namespace RpCompanion.Models;

/// <summary>
/// Womit ein hervorgehobenes Stück markiert ist; jede Art kann ihre eigene Farbe haben.
/// Wird als Zahl gespeichert: neue Werte nur am Ende anfügen.
/// </summary>
public enum RpMark
{
    None,
    Star,
    Angle,
    Square,
    Quote,
}

/// <summary>Ein Textstück in der Grundfarbe oder in der Hervorhebungsfarbe.</summary>
/// <param name="Link">Nummer des Gegenstandslinks ab 1, 0 für normalen Text.</param>
/// <param name="Mark">Bei hervorgehobenen Stücken: das Zeichen, das sie umgibt.</param>
public readonly record struct TextSegment(string Text, bool IsHighlighted, int Link = 0, RpMark Mark = RpMark.None);

/// <summary>
/// Zerlegt Chattext in normale und hervorgehobene Teile. Die Begrenzungszeichen
/// gehören jeweils zum hervorgehobenen Teil.
/// </summary>
public static class HighlightSegmenter
{
    /// <summary>Alle Zeichen, die sich färben und ausblenden lassen.</summary>
    public static readonly IReadOnlyList<RpMark> AllMarks = [RpMark.Star, RpMark.Angle, RpMark.Square, RpMark.Quote];

    /// <summary>
    /// Für den noch nicht gesendeten Text: Bei einem Emote-Befehl wird wie bei
    /// <see cref="Speech"/> getrennt (der Befehl zählt zum Emote), sonst wie bei
    /// <see cref="Actions"/>.
    /// </summary>
    /// <param name="emoteByDefault">Text ohne Befehl wird als Emote gesendet.</param>
    /// <param name="colors">RP-Farben für diesen Tab an; sonst bleibt alles in der Grundfarbe.</param>
    /// <param name="quotes">Auch außerhalb von Emotes Rede erkennen, siehe <see cref="Actions"/>.</param>
    public static (bool IsEmote, IReadOnlyList<TextSegment> Segments) Input(
        string text,
        bool emoteByDefault = false,
        bool colors = true,
        bool quotes = false)
    {
        var command = EmoteCommandLength(text);

        if (!colors)
            return ((emoteByDefault && !text.StartsWith('/')) || command > 0, [new TextSegment(text, false)]);

        if (emoteByDefault && !text.StartsWith('/'))
            return (true, Speech(text));

        return command == 0
            ? (false, Actions(text, quotes))
            : (true, [new TextSegment(text[..command], false), .. Speech(text[command..])]);
    }

    /// <summary>Länge des Emote-Befehls samt Leerzeichen, 0 wenn der Text keiner ist.</summary>
    private static int EmoteCommandLength(string text)
    {
        if (!text.StartsWith('/') || text.IndexOf(' ') is not (> 0 and var space))
            return 0;

        return MessageSplitter.Canonical(text[..space]) is "/em" or "/me" or "/emote" ? space + 1 : 0;
    }

    /// <summary>
    /// Wörtliche Rede in einem Emote. Fehlt das schließende Zeichen, gilt alles
    /// bis zum Ende als Rede, wie bei auf mehrere Nachrichten verteilten Sätzen üblich.
    /// </summary>
    public static IReadOnlyList<TextSegment> Speech(string text)
    {
        var segments = new List<TextSegment>();
        var start = 0;
        string? closers = null; // null = außerhalb der Rede

        for (var i = 0; i < text.Length; i++)
        {
            if (closers is null)
            {
                // Ein alleinstehendes » oder « (oft als Fortsetzungszeichen benutzt) ist keine Rede.
                var standsAlone = text[i] is '«' or '»'
                    && (i + 1 >= text.Length || char.IsWhiteSpace(text[i + 1]));
                closers = standsAlone ? null : QuoteClosersFor(text[i]);
                if (closers is not null)
                {
                    Add(segments, text, start, i, highlighted: false);
                    start = i;
                }
            }
            else if (closers.Contains(text[i]))
            {
                Add(segments, text, start, i + 1, highlighted: true, RpMark.Quote);
                start = i + 1;
                closers = null;
            }
        }

        Add(segments, text, start, text.Length, highlighted: closers is not null, RpMark.Quote);
        return segments;
    }

    /// <summary>
    /// Handlungen in gesprochenem Text: <c>*nickt*</c>, <c>**nickt**</c>, <c>&lt;nickt&gt;</c>
    /// oder <c>[nickt]</c>; Letzteres etwa für Emotes im Gruppenchat, die nicht alle in der
    /// Nähe sehen sollen. Anders als bei der Rede ist ein schließendes Zeichen Pflicht,
    /// damit "&lt;3" oder eine Korrektur wie "*meine" nichts einfärben.
    /// </summary>
    /// <param name="quotes">
    /// Auch Text in Anführungszeichen hervorheben. Nur sinnvoll, wenn er eine eigene Farbe
    /// hat; sonst sähe er aus wie der Text darum.
    /// </param>
    public static IReadOnlyList<TextSegment> Actions(string text, bool quotes = false)
    {
        var segments = new List<TextSegment>();
        var start = 0;
        var i = 0;

        while (i < text.Length)
        {
            var end = text[i] switch
            {
                '*' => EndOfStarAction(text, i),
                '<' => EndOfBracketAction(text, i),
                '[' => EndOfSquareAction(text, i),
                _ when quotes => EndOfQuote(text, i),
                _ => -1,
            };

            if (end < 0)
            {
                // Sternchenfolgen als Ganzes überspringen.
                i = text[i] == '*' ? SkipStars(text, i) : i + 1;
                continue;
            }

            Add(segments, text, start, i, highlighted: false);
            Add(segments, text, i, end, highlighted: true, text[i] switch
            {
                '*' => RpMark.Star,
                '<' => RpMark.Angle,
                '[' => RpMark.Square,
                _ => RpMark.Quote,
            });
            start = i = end;
        }

        Add(segments, text, start, text.Length, highlighted: false);
        return segments;
    }

    /// <returns>Index hinter den schließenden Sternchen oder -1.</returns>
    private static int EndOfStarAction(string text, int open)
    {
        var content = SkipStars(text, open);
        if (content >= text.Length || char.IsWhiteSpace(text[content]))
            return -1;

        // Das nächste Sternchen entscheidet: Nach einem Leerzeichen beginnt es etwas Neues.
        var close = text.IndexOf('*', content);
        if (close < 0 || char.IsWhiteSpace(text[close - 1]))
            return -1;

        return SkipStars(text, close);
    }

    /// <returns>Index hinter der schließenden Klammer oder -1.</returns>
    private static int EndOfBracketAction(string text, int open)
    {
        var content = open + 1;
        if (content >= text.Length || char.IsWhiteSpace(text[content]))
            return -1;

        var close = text.IndexOfAny(['<', '>'], content);
        if (close <= content || text[close] != '>' || char.IsWhiteSpace(text[close - 1]))
            return -1;

        // <item>, <t> und Co. ersetzt das Spiel selbst; das sind keine Handlungen.
        if (GamePlaceholders.IsPlaceholder(text[content..close]))
            return -1;

        return close + 1;
    }

    /// <returns>Index hinter der schließenden eckigen Klammer oder -1.</returns>
    private static int EndOfSquareAction(string text, int open)
    {
        var content = open + 1;
        if (content >= text.Length || char.IsWhiteSpace(text[content]))
            return -1;

        var close = text.IndexOfAny(['[', ']'], content);
        if (close <= content || text[close] != ']' || char.IsWhiteSpace(text[close - 1]))
            return -1;

        return close + 1;
    }

    /// <returns>Index hinter dem schließenden Anführungszeichen oder -1.</returns>
    private static int EndOfQuote(string text, int open)
    {
        // Maße wie 5" und einzelne Zeichen bleiben normaler Text.
        var content = open + 1;
        if (QuoteClosersFor(text[open]) is not { } closers
            || content >= text.Length || char.IsWhiteSpace(text[content]))
        {
            return -1;
        }

        var close = text.AsSpan(content).IndexOfAny(closers);
        return close > 0 ? content + close + 1 : -1;
    }

    /// <summary>
    /// Für die Anzeige ohne Zeichen: Hervorgehobene Stücke verlieren ihre Sternchen,
    /// Klammern und Anführungszeichen, die Farbe zeigt weiter, was Handlung oder Rede ist.
    /// Links bleiben, wie sie sind.
    /// </summary>
    /// <param name="hidden">Nur diese Zeichen weglassen.</param>
    public static IReadOnlyList<TextSegment> WithoutMarkers(
        IReadOnlyList<TextSegment> segments, IReadOnlySet<RpMark> hidden)
    {
        if (hidden.Count == 0)
            return segments;

        var result = new List<TextSegment>(segments.Count);
        foreach (var segment in segments)
        {
            if (!segment.IsHighlighted || segment.Link != 0 || !hidden.Contains(segment.Mark))
            {
                result.Add(segment);
                continue;
            }

            var text = Unwrap(segment.Text, segment.Mark);
            if (text.Length > 0)
                result.Add(segment with { Text = text });
        }

        return result;
    }

    // Ein Link mittendrin teilt das Stück; jeder Teil verliert nur das Zeichen an seinem Rand. Andere
    // Zeichen direkt daneben bleiben, etwa das Herz in "[<3]".
    private static string Unwrap(string text, RpMark mark)
    {
        switch (mark)
        {
            case RpMark.Star:
                return text.Trim('*');
            case RpMark.Angle:
                return text.TrimStart('<').TrimEnd('>');
            case RpMark.Square:
                return text.TrimStart('[').TrimEnd(']');
        }

        var start = QuoteClosersFor(text[0]) is not null ? 1 : 0;
        var end = text.Length > start && "\"“”»«".Contains(text[^1]) ? text.Length - 1 : text.Length;
        return text[start..end];
    }

    private static int SkipStars(string text, int index)
    {
        while (index < text.Length && text[index] == '*')
            index++;

        return index;
    }

    // Einfache Anführungszeichen fehlen bewusst: Sie wären nicht von Apostrophen zu unterscheiden.
    private static string? QuoteClosersFor(char opener) => opener switch
    {
        '"' => "\"",
        '„' => "“”\"", // „ … “
        '“' => "”\"",       // “ … ”
        '«' => "»",         // « … »
        '»' => "«",         // » … «
        _ => null,
    };

    private static void Add(
        List<TextSegment> segments, string text, int start, int end, bool highlighted, RpMark mark = RpMark.None)
    {
        if (end > start)
            segments.Add(new TextSegment(text[start..end], highlighted, Mark: highlighted ? mark : RpMark.None));
    }
}
