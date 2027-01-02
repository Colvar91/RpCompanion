using System.Text.RegularExpressions;

namespace RpCompanion.Models;

/// <summary>Ein Wort, das die Rechtschreibhilfe nicht kennt, mit seiner Stelle im Text.</summary>
public readonly record struct UnknownWord(int Start, int Length)
{
    public int End => Start + Length;
}

/// <summary>
/// Findet falsch geschriebene deutsche Wörter in einer Nachricht und schlägt vor, was gemeint war.
/// Im Zweifel gilt ein Wort als richtig: Wer sich unsicher ist, dem hilft ein falscher Alarm nicht.
/// </summary>
/// <param name="isAccepted">Was außer dem Wörterbuch richtig ist: Namen aus dem Chat, Begriffe aus dem Spiel, selbst Gemerktes.</param>
/// <param name="learn">Merkt sich ein Wort auf Dauer als richtig.</param>
public sealed partial class SpellChecker(GermanWords words, Func<string, bool> isAccepted, Action<string>? learn = null)
{
    private const int ShortestHead = 3;
    private const int ShortestTail = 3;
    private const int ShortestVerb = 4;
    private const int ShortestAdjective = 6;

    // Solche Teile kommen in zusammengesetzten Wörtern wirklich vor; bei seltenen entstünde
    // aus mancher falschen Schreibung zufällig ein "Wort".
    private const int CommonPart = 7;
    private const int ShortPart = 12;

    private const int VeryCommon = 13;
    private const int VeryLong = 21;

    private const float FrequencyWeight = 0.05f;
    private const float OtherCase = 0.25f;

    // Endungen von Eigenschaftswörtern: "moosbedeckten", "taufeuchte", "vielsagend", "augenzwinkernd".
    private static readonly string[] AdjectiveEndings =
        ["e", "en", "er", "es", "em", "end", "elnd", "ernd", "elt", "ert", "ig", "lich", "isch"];

    // Womit ein Partizip auf "t" beginnt: "tränen-überströmt", "wetter-gegerbt", "wind-zerzaust".
    private static readonly string[] ParticipleStarts = ["ge", "be", "ver", "zer", "ent", "er", "über", "um", "durch"];

    // Sie stehen auch hinter kurzen Wörtern: "eisblau", "zornesrot".
    private static readonly HashSet<string> Colors = ["rot", "blau", "grün", "gelb", "grau", "braun", "blond", "weiß", "schwarz"];

    // Trennbare Vorsilben: "raus-zu-kommen", "zusammen-bleiben". Nicht jede Verbindung steht im Wörterbuch.
    private static readonly string[] Prefixes =
    [
        "zusammen", "zurück", "herunter", "hinunter", "herüber", "hinüber", "hinterher", "auseinander", "aneinander", "durcheinander",
        "entgegen", "herein", "hinein", "heraus", "hinaus", "herauf", "hinauf", "herum", "herab", "hinab", "heran", "hinweg",
        "vorbei", "voran", "voraus", "weiter", "wieder", "runter", "rüber", "fort", "nach", "raus", "rein", "rauf", "rum",
        "durch", "über", "unter", "fest", "fern", "frei", "mit", "her", "hin", "weg", "los", "vor", "auf", "aus", "ein", "ran",
        "bei", "ab", "an", "um", "zu",
    ];

    private readonly Dictionary<string, bool> known = new(StringComparer.Ordinal);

    /// <summary>Ändert sich, sobald frühere Ergebnisse nicht mehr gelten.</summary>
    public int Version { get; private set; }

    /// <summary>Alle unbekannten Wörter, ohne Befehle, Adressen, Platzhalter und übersetzte Begriffe.</summary>
    public IReadOnlyList<UnknownWord> Check(string text)
    {
        List<UnknownWord>? found = null;
        IReadOnlyList<ChatLink>? addresses = null;
        foreach (Match match in Word().Matches(text, BodyStart(text)))
        {
            if (IsKnown(match.Value) || IsSpecial(text, match.Index, match.Length))
                continue;

            addresses ??= ChatLinks.WithUrls([], text);
            if (addresses.Any(link => match.Index < link.End && match.Index + match.Length > link.Start))
                continue;

            (found ??= []).Add(new UnknownWord(match.Index, match.Length));
        }

        return found ?? (IReadOnlyList<UnknownWord>)[];
    }

    /// <summary>Aufrufen, wenn sich geändert hat, was als richtig gilt.</summary>
    public void Forget()
    {
        known.Clear();
        Version++;
    }

    /// <summary>Dieses Wort ist richtig und wird nicht mehr unterstrichen.</summary>
    public void Learn(string word)
    {
        learn?.Invoke(word);
        Forget();
    }

    public bool IsKnown(string word)
    {
        if (!known.TryGetValue(word, out var result))
            known[word] = result = Judge(word);

        return result;
    }

    /// <summary>Die wahrscheinlichsten Schreibungen, die beste zuerst.</summary>
    public IReadOnlyList<string> Suggest(string word, int limit)
    {
        var (stem, ending) = SplitEnding(word);
        var capital = char.IsUpper(stem[0]);
        var ranked = new List<(string Word, float Score)>();
        if (words.IsWrong(stem, out var right) && right is not null)
            ranked.Add((right, -10));

        AddTwoWords(stem, ranked);

        // Nur klein geschrieben: "tavernentür". Ein Eigenschaftswort wäre groß nur am Satzanfang richtig.
        if (!capital && IsKnown(Capital(stem)) && !IsCompoundAdjective(stem))
            ranked.Add((Capital(stem), -1.2f));

        // Erst nah suchen; weiter nur, wenn dort nicht genug Brauchbares steht.
        foreach (var budget in Budgets(stem.Length))
        {
            var similar = words.Similar(stem, budget);
            ranked.AddRange(similar.Select(entry => (
                capital ? Capital(entry.Word) : entry.Word,
                entry.Distance - FrequencyWeight * entry.Frequency + (char.IsUpper(entry.Word[0]) == capital ? 0 : OtherCase))));
            if (similar.Count(entry => entry.Frequency >= CommonPart) >= limit)
                break;

            // Sehr lange Wörter verwechselt man kaum, und gerade bei ihnen dauert die weite Suche.
            if (similar.Count > 0 && stem.Length >= VeryLong)
                break;
        }

        if (ranked.Count < limit)
            AddCompounds(stem, ranked);

        return
        [
            .. ranked
                .Where(entry => entry.Word != stem && entry.Word.Split(' ').All(IsKnown))
                .GroupBy(entry => entry.Word)
                .Select(group => (Word: group.Key + ending, Score: group.Min(entry => entry.Score)))
                .OrderBy(entry => entry.Score)
                .ThenBy(entry => entry.Word, StringComparer.Ordinal)
                .Take(limit)
                .Select(entry => entry.Word),
        ];
    }

    /// <summary>"garnicht": zwei häufige Wörter, zwischen denen nur das Leerzeichen fehlt.</summary>
    private void AddTwoWords(string stem, List<(string Word, float Score)> ranked)
    {
        for (var cut = 2; cut <= stem.Length - 2; cut++)
        {
            var left = stem[..cut];
            var right = stem[cut..].ToLowerInvariant();
            if (!words.Contains(right))
                right = Capital(right);

            var frequency = Math.Min(words.Frequency(Lower(left)), words.Frequency(right));
            if (frequency >= VeryCommon)
                ranked.Add(($"{left} {right}", 1.1f - FrequencyWeight * frequency));
        }
    }

    /// <summary>"Tavernentühr": Ein Teil stimmt, der andere ist falsch geschrieben.</summary>
    private void AddCompounds(string stem, List<(string Word, float Score)> ranked)
    {
        for (var cut = ShortestHead + 1; cut < stem.Length - ShortestTail; cut++)
        {
            var (head, tail) = (Capital(stem[..cut]), Capital(stem[cut..]));
            if (IsHead(head))
            {
                ranked.AddRange(words.Similar(tail, 1f)
                    .Where(entry => entry.Frequency >= CommonPart && char.IsUpper(entry.Word[0]))
                    .Select(entry => (head + Lower(entry.Word), entry.Distance + 1 - FrequencyWeight * entry.Frequency)));
            }

            if (words.Frequency(tail) >= CommonPart)
            {
                ranked.AddRange(words.Similar(head, 1f)
                    .Where(entry => IsHead(Capital(entry.Word)))
                    .Select(entry => (Capital(entry.Word) + Lower(tail), entry.Distance + 1 - FrequencyWeight * entry.Frequency)));
            }
        }
    }

    private static IEnumerable<float> Budgets(int length) => length switch
    {
        <= 3 => [1f, 1.3f],
        <= 5 => [1f, 1.7f],
        <= 8 => [1f, 1.6f, 2.2f],
        _ => [1f, 1.6f, 2.4f],
    };

    private bool Judge(string word)
    {
        // Einzelne Buchstaben, Abkürzungen und was jemand in Großbuchstaben ruft.
        if (word.Length < 2 || word.All(c => char.IsUpper(c) || !char.IsLetter(c)))
            return true;

        // Andere Schriften, etwa ein japanischer Name mit lateinischen Zeichen darin.
        if (word.Any(c => c > 0x24F && c is not ('’' or 'ẞ')))
            return true;

        // "Jaaaa", "neeein": gezogen, nicht falsch.
        if (Stretched().IsMatch(word))
            return true;

        var plain = word.Replace('’', '\'').Trim('\'');
        if (plain.Length < 2 || Accepts(plain))
            return true;

        var (stem, ending) = SplitEnding(plain);
        return ending.Length > 0 && Accepts(stem);
    }

    private bool Accepts(string word)
    {
        // "Kiras Schwester": bei Namen auch mit s.
        if (isAccepted(word) || (word.Length > ShortestHead && word[^1] == 's' && isAccepted(word[..^1])))
            return true;

        if (words.IsWrong(word, out _))
            return false;

        if (words.Contains(word))
            return true;

        // Am Satzanfang, nach einem Anführungszeichen und in "das Schöne" steht auch anderes groß.
        var capital = char.IsUpper(word[0]);
        if (capital && word.AsSpan(1).ContainsAnyInRange('A', 'Z'))
            return false;

        return (capital && words.Contains(Lower(word)))
            || IsSeparable(Lower(word))
            || (capital && IsCompoundNoun(word))
            || IsCompoundAdjective(Lower(word));
    }

    private bool IsSeparable(string word)
    {
        foreach (var prefix in Prefixes)
        {
            if (!word.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            var rest = word.AsSpan(prefix.Length);
            if (rest.Length >= ShortestVerb && IsVerbForm(rest))
                return true;
            if (rest.StartsWith("zu") && rest.Length >= 2 + ShortestVerb && IsVerbForm(rest[2..]))
                return true;
        }

        return false;
    }

    private bool IsVerbForm(ReadOnlySpan<char> word) =>
        word[^1] is 'n' or 't' or 'e' or 'd' && words.Frequency(word) >= CommonPart;

    /// <summary>"Tavernentür": hinten ein Hauptwort, davor ein oder mehrere Wörter.</summary>
    private bool IsCompoundNoun(string word)
    {
        for (var cut = ShortestHead; cut <= word.Length - ShortestTail; cut++)
        {
            var tail = Capital(word[cut..]);
            if (words.Frequency(tail) >= (tail.Length == ShortestTail ? ShortPart : CommonPart) && IsHead(Capital(word[..cut])))
                return true;
        }

        return false;
    }

    /// <summary>"moosbedeckten", "achselzuckend", "eisblau": hinten ein Eigenschaftswort oder Partizip.</summary>
    private bool IsCompoundAdjective(string word)
    {
        for (var cut = ShortestHead; cut < word.Length; cut++)
        {
            var tail = word[cut..];
            if (IsAdjective(tail) && IsHead(Capital(word[..cut])))
                return true;
        }

        return false;
    }

    private bool IsAdjective(string tail) =>
        Colors.Contains(tail)
        || (tail.Length >= ShortestAdjective && words.Frequency(tail) >= 0
            && (AdjectiveEndings.Any(ending => tail.EndsWith(ending, StringComparison.Ordinal))
                || (tail[^1] == 't' && ParticipleStarts.Any(start => tail.StartsWith(start, StringComparison.Ordinal)))));

    private bool IsHead(string head)
    {
        if (IsPart(head))
            return true;

        // Dazwischen ein s oder n: "Arbeits|zimmer", "Tavernen|tür". Weggefallenes e: "Schul|haus".
        // Der Stamm eines Verbs: "Trenn|linie", "Flüster|gespräch".
        return (head[^1] is 's' or 'n' && head.Length > ShortestHead && IsPart(head[..^1]))
            || (head.Length > ShortestHead && words.Frequency(head + "e") >= CommonPart + 2)
            || (head.Length > ShortestHead + 1 && words.Frequency(Lower(head) + (head.EndsWith("er", StringComparison.Ordinal) ? "n" : "en")) >= CommonPart + 2);
    }

    private bool IsPart(string part) =>
        words.Frequency(part) >= CommonPart
        || (part.Length > ShortestHead && words.Frequency(Lower(part)) >= CommonPart + 4);

    /// <summary>"geht's", "Mira's": Was hinter dem Strich steht, gehört nicht zum Wort.</summary>
    private static (string Stem, string Ending) SplitEnding(string word)
    {
        var at = word.LastIndexOfAny(['\'', '’']);
        return at > 1 && word.Length - at <= 3 ? (word[..at], word[at..]) : (word, string.Empty);
    }

    private static string Capital(string word) => char.ToUpperInvariant(word[0]) + word[1..];

    private static string Lower(string word) => char.ToLowerInvariant(word[0]) + word[1..];

    /// <summary>Wo der geschriebene Text beginnt: hinter "/em", "/tell Kira Falkenau@Phoenix" oder "/tell &lt;t&gt;".</summary>
    private static int BodyStart(string text)
    {
        if (!text.StartsWith('/'))
            return 0;

        var space = text.IndexOf(' ');
        if (space < 0 || !MessageSplitter.IsChatCommand(text[..space]))
            return text.Length;

        return MessageSplitter.BodyStart(text);
    }

    /// <summary>Teil eines übersetzten Begriffs, eines Platzhalters wie &lt;se.1&gt; oder einer Angabe mit Ziffern.</summary>
    private static bool IsSpecial(string text, int start, int length)
    {
        var end = start + length;
        if ((start > 0 && char.IsDigit(text[start - 1])) || (end < text.Length && char.IsDigit(text[end]))
            || PhraseBook.IsInside(text, start + 1))
        {
            return true;
        }

        if (start == 0 || text[start - 1] != '<' || text.IndexOf('>', start) is not (>= 0 and var close))
            return false;

        return GamePlaceholders.IsPlaceholder(text[start..close]);
    }

    // Buchstaben, dazwischen auch ein Apostroph. Ein Bindestrich trennt: "Taverne-Abend" sind zwei.
    [GeneratedRegex(@"\p{L}+(?:['’]\p{L}+)*")]
    private static partial Regex Word();

    [GeneratedRegex(@"(\p{L})\1\1", RegexOptions.IgnoreCase)]
    private static partial Regex Stretched();
}
