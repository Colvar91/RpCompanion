using System.Globalization;
using System.Text.RegularExpressions;

namespace RpCompanion.Models;

/// <summary>Was für eine Stelle zum Teilen das ist, von gut nach schlecht.</summary>
public enum BreakKind
{
    /// <summary>Hier darf nicht geteilt werden.</summary>
    None,

    /// <summary>Nach einem Satz.</summary>
    Sentence,

    /// <summary>Wo eine *Handlung* oder Rede beginnt oder endet.</summary>
    SpanEdge,

    /// <summary>Nach Komma, Semikolon, Doppelpunkt oder Gedankenstrich.</summary>
    Clause,

    /// <summary>Vor einem Bindewort wie "und" oder "aber".</summary>
    Conjunction,

    /// <summary>Irgendein Leerzeichen, im Japanischen zwischen zwei Zeichen.</summary>
    Word,

    /// <summary>Mitten im Wort, nur wenn es nicht anders geht.</summary>
    Hard,
}

/// <summary>
/// Wie gut sich ein Text an jeder Stelle teilen lässt, als Kosten: je kleiner, desto besser
/// liest sich der Schnitt für jemanden, der jeden Teil einzeln sieht. In einer *Handlung*
/// oder Rede kostet jeder Schnitt mehr, denn ohne Plugin stünde dort ein einzelnes Sternchen
/// oder Anführungszeichen. Übersetzte Begriffe, Platzhalter wie &lt;t&gt; und zusammengesetzte
/// Zeichen wie Emojis werden nie zerteilt, Webadressen nur, wenn es nicht anders geht.
/// </summary>
public sealed partial class BreakMap
{
    public const int Forbidden = int.MaxValue;

    public const int SentenceCost = 0;

    /// <summary>Ein Satzende, nach dem es klein weitergeht, etwa nach "…".</summary>
    public const int WeakSentenceCost = 20;

    public const int SpanEdgeCost = 10;
    public const int ClauseCost = 30;
    public const int ConjunctionCost = 45;
    public const int WordCost = 70;
    public const int HardCost = 400;
    public const int InsideSpanCost = 25;
    public const int InsideUrlCost = 300;

    /// <summary>Nur, wenn es wirklich keine andere Stelle gibt; schlechter als mitten im Wort.</summary>
    public const int LastResortCost = 1000;

    // Satzzeichen und was nach ihnen eine Rede oder Handlung schließt.
    private const string SentenceEnds = ".!?…。！？";
    private const string Closers = "\"“”»«*>)]」』";

    // Im Japanischen beginnt keine Zeile mit diesen Zeichen und endet keine mit jenen.
    private const string NeverFirst = "。、，．！？」』）】〕〉》ー々〜…‥・：；ぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ";
    private const string NeverLast = "「『（【〔〈《";

    // Davor steht oft ein Zeichen, das eine Handlung oder Rede eröffnet.
    private const string Openers = "*\"„“»«<[(「『";

    // Nach diesen Abkürzungen geht der Satz weiter, obwohl ein Punkt steht.
    private static readonly HashSet<string> Abbreviations =
    [
        "dr", "mr", "mrs", "ms", "prof", "st", "sr", "jr", "hr", "fr", "frl", "nr", "ca", "bzw", "usw",
        "evtl", "ggf", "vgl", "inkl", "exkl", "bspw", "sog", "str", "tel", "vs", "mio", "mrd", "jh", "jhd",
        "mme", "mlle", "mgr", "cf", "approx", "gen", "lt", "sgt", "capt", "col", "rev", "hl", "abs",
        "abt", "allg", "bzgl", "ehem", "eigtl", "geb", "gegr", "insb", "ugs", "urspr", "zzgl", "od",
        "etw", "jmd", "ex", "env", "resp", "sth", "sb",
    ];

    // Vor diesen Wörtern beginnt ein neuer Satzteil.
    private static readonly HashSet<string> Conjunctions =
    [
        "und", "oder", "aber", "doch", "denn", "sondern", "weil", "dass", "daß", "als", "wenn", "während",
        "bevor", "nachdem", "damit", "sodass", "obwohl", "wobei", "dann", "bis",
        "and", "but", "or", "so", "because", "while", "before", "after", "then", "though", "although", "until",
        "when",
        "et", "mais", "ou", "donc", "car", "puis", "alors", "quand", "lorsque", "pendant", "avant", "après",
    ];

    private readonly int[] costs;
    private readonly int[] resume;
    private readonly BreakKind[] kinds;

    private BreakMap(string text, int[] costs, int[] resume, BreakKind[] kinds)
    {
        Text = text;
        this.costs = costs;
        this.resume = resume;
        this.kinds = kinds;
    }

    public string Text { get; }

    /// <summary>Was ein Schnitt vor Zeichen <paramref name="cut"/> kostet; <see cref="Forbidden"/>, wo keiner geht.</summary>
    public int Cost(int cut) => costs[cut];

    /// <summary>Wo der nächste Teil nach einem Schnitt bei <paramref name="cut"/> beginnt, hinter den Leerzeichen.</summary>
    public int Resume(int cut) => resume[cut];

    public BreakKind Kind(int cut) => kinds[cut];

    /// <summary>Bewertet jede Stelle des Textes; vorn und hinten ohne Leerzeichen erwartet.</summary>
    public static BreakMap Analyze(string text)
    {
        var n = text.Length;
        var costs = new int[n + 1];
        var resume = new int[n + 1];
        var kinds = new BreakKind[n + 1];
        Array.Fill(costs, Forbidden);

        var whole = WholeCharacters(text);
        var locked = LockedRanges(text);
        var (inside, edges) = Spans(text);
        var inUrl = new bool[n + 1];
        foreach (Match url in Url().Matches(text))
            Array.Fill(inUrl, true, url.Index + 1, url.Length - 1);

        var next = n;
        for (var cut = n - 1; cut >= 1; cut--)
        {
            if (text[cut] != ' ')
                next = cut;

            resume[cut] = next;

            // Ein Schnitt mitten in Leerzeichen gleicht dem an ihrem Anfang.
            if (text[cut - 1] == ' ' || !whole[cut] || locked[cut])
                continue;

            var (kind, cost) = text[cut] == ' ' ? AtSpace(text, cut, next, edges) : WithoutSpace(text, cut);
            if (kind is BreakKind.Hard && inUrl[cut])
                cost += InsideUrlCost;
            if (inside[cut] && kind != BreakKind.SpanEdge)
                cost += InsideSpanCost;

            // Endete der Teil mit "…" oder "(1/2)", hielte der Empfänger das für ein Fortsetzungszeichen
            // und nähme es weg. Ganz verboten ist es nicht: Mancher Text besteht nur aus solchen Zeichen.
            if (LooksLikeMark(text, cut))
                cost += LastResortCost;

            costs[cut] = cost;
            kinds[cut] = kind;
        }

        return new BreakMap(text, costs, resume, kinds);
    }

    private static (BreakKind, int) AtSpace(string text, int cut, int next, bool[] edges)
    {
        var (kind, cost) = (BreakKind.Word, WordCost);
        void Offer(BreakKind candidate, int price)
        {
            if (price < cost)
                (kind, cost) = (candidate, price);
        }

        if (EndsSentence(text, cut - 1) && !IsAbbreviation(text, cut))
            Offer(BreakKind.Sentence, StartsLowercase(text, next) ? WeakSentenceCost : SentenceCost);

        if (edges[cut] || edges[next])
            Offer(BreakKind.SpanEdge, SpanEdgeCost);

        var before = text[cut - 1];
        if (before is ',' or ';' or ':' or ')' || (before is '–' or '—' or '-' && cut >= 2 && text[cut - 2] == ' '))
            Offer(BreakKind.Clause, ClauseCost);

        if (Conjunctions.Contains(WordAt(text, next)))
            Offer(BreakKind.Conjunction, ConjunctionCost);

        return (kind, cost);
    }

    private static bool LooksLikeMark(string text, int cut) =>
        "….→>»+)]".Contains(text[cut - 1])
        && ContinuationMarks.Find(text[Math.Max(0, cut - 20)..cut]) is not null;

    /// <summary>Ohne Leerzeichen: im Japanischen ganz normal, sonst mitten im Wort.</summary>
    private static (BreakKind, int) WithoutSpace(string text, int cut)
    {
        var before = text[cut - 1];
        if (NeverFirst.Contains(text[cut]) || NeverLast.Contains(before))
            return (BreakKind.Hard, HardCost);

        if (before is '。' or '！' or '？')
            return (BreakKind.Sentence, SentenceCost);

        // Nach der Rede geht es oft mit "と言った" weiter; besser als mittendrin ist es trotzdem.
        if (before is '」' or '』')
            return (BreakKind.SpanEdge, SpanEdgeCost);

        if (before is '、' or '，')
            return (BreakKind.Clause, ClauseCost);

        return IsBetweenWords(before, text[cut]) ? (BreakKind.Word, WordCost) : (BreakKind.Hard, HardCost);
    }

    /// <summary>Zwischen zwei Begriffen oder Schriftzeichen ist ein Schnitt so gut wie zwischen Wörtern.</summary>
    public static bool IsBetweenWords(char before, char after) =>
        (MessageSplitter.IsCjk(before) && MessageSplitter.IsCjk(after)) || before == PhraseBook.Close || after == PhraseBook.Open;

    private static bool EndsSentence(string text, int index)
    {
        var c = text[index];
        if (SentenceEnds.Contains(c))
            return true;

        // "Halt!", *nickt.* oder *"Halt!"* – nur wenn davor ein Satz endet, sonst ginge es mitten
        // im Satz weiter.
        var end = SkipClosers(text, index);
        return end < index && end >= 0 && SentenceEnds.Contains(text[end]);
    }

    /// <summary>Das letzte Zeichen vor allen schließenden Zeichen, die bei <paramref name="index"/> enden.</summary>
    private static int SkipClosers(string text, int index)
    {
        while (index >= 0 && Closers.Contains(text[index]))
            index--;

        return index;
    }

    /// <summary>"Dr. Kim", "z. B. so", "am 3. Tag": Der Punkt beendet hier keinen Satz.</summary>
    private static bool IsAbbreviation(string text, int cut)
    {
        // Nach "!", "?" und "…" endet der Satz immer, nach "..." auch.
        var dot = SkipClosers(text, cut - 1);
        if (dot < 1 || text[dot] != '.' || text[dot - 1] == '.')
            return false;

        var start = dot;
        while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] == '.'))
            start--;

        var word = text[start..dot].ToLowerInvariant();
        if (word.Length == 0)
            return false;

        // Abkürzungen mit Punkt darin, Initialen und Ordnungszahlen bis 99. Das englische "I" ist
        // ein Wort: "So do I."
        return word.Contains('.')
            || (word.Length == 1 && char.IsLetter(word[0]) && word != "i")
            || (word.Length <= 2 && word.All(char.IsAsciiDigit))
            || Abbreviations.Contains(word);
    }

    /// <summary>Geht es nach dem Schnitt klein weiter, war es wohl kein ganzer Satz.</summary>
    private static bool StartsLowercase(string text, int index)
    {
        while (index < text.Length && Openers.Contains(text[index]))
            index++;

        return index < text.Length && char.IsLower(text[index]);
    }

    /// <summary>Das Wort ab <paramref name="index"/> in Kleinbuchstaben, ohne Zeichen davor.</summary>
    private static string WordAt(string text, int index)
    {
        while (index < text.Length && Openers.Contains(text[index]))
            index++;

        var end = index;
        while (end < text.Length && char.IsLetter(text[end]))
            end++;

        return text[index..end].ToLowerInvariant();
    }

    /// <summary>Wo ein Zeichen endet, wie es auf dem Bildschirm steht: Emojis, Akzente und Flaggen bleiben ganz.</summary>
    private static bool[] WholeCharacters(string text)
    {
        var whole = new bool[text.Length + 1];
        for (var i = 0; i < text.Length; i += StringInfo.GetNextTextElementLength(text, i))
            whole[i] = true;

        whole[text.Length] = true;
        return whole;
    }

    /// <summary>Stellen in übersetzten Begriffen und Platzhaltern wie &lt;t&gt; oder &lt;se.1&gt;.</summary>
    private static bool[] LockedRanges(string text)
    {
        var locked = new bool[text.Length + 1];

        // Wie PhraseBook.IsInside, nur für alle Stellen auf einmal.
        var open = -1;
        var close = -1;
        for (var cut = 1; cut <= text.Length; cut++)
        {
            if (text[cut - 1] == PhraseBook.Open)
            {
                open = cut - 1;
                close = text.IndexOf(PhraseBook.Close, open);
            }

            locked[cut] = open >= 0 && close >= cut;
        }

        foreach (Match placeholder in Placeholder().Matches(text))
        {
            if (GamePlaceholders.IsPlaceholder(placeholder.Groups[1].Value))
                Array.Fill(locked, true, placeholder.Index + 1, placeholder.Length - 1);
        }

        return locked;
    }

    /// <summary>
    /// Handlungen und Rede, so wie der Chat sie färbt: welche Stellen darin liegen und wo
    /// eine beginnt oder endet.
    /// </summary>
    private static (bool[] Inside, bool[] Edges) Spans(string text)
    {
        var inside = new bool[text.Length + 1];
        var edges = new bool[text.Length + 1];
        var position = 0;

        foreach (var segment in HighlightSegmenter.Actions(text, quotes: true))
        {
            var end = position + segment.Text.Length;
            if (segment.IsHighlighted && segment.Link == 0)
            {
                edges[position] = true;
                edges[end] = true;
                if (end - position > 1)
                    Array.Fill(inside, true, position + 1, end - position - 1);
            }

            position = end;
        }

        // Japanische Rede färbt der Chat nicht, geteilt werden soll sie trotzdem nicht.
        foreach (Match speech in JapaneseSpeech().Matches(text))
            Array.Fill(inside, true, speech.Index + 1, speech.Length - 1);

        return (inside, edges);
    }

    [GeneratedRegex(@"(?:https?://|www\.)\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Url();

    [GeneratedRegex("「[^「」]*」|『[^『』]*』")]
    private static partial Regex JapaneseSpeech();

    [GeneratedRegex(@"<([^<>\s]{1,24})>")]
    private static partial Regex Placeholder();
}
