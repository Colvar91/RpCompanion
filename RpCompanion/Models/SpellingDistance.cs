namespace RpCompanion.Models;

/// <summary>
/// Wie weit ein getipptes Wort von einem aus dem Wörterbuch entfernt ist. Ein beliebiger Fehler
/// zählt 1. Was gleich klingt oder sich spiegelt ("fileicht", "Farat", "dald"), zählt weniger: So
/// steht auch bei mehreren solchen Fehlern das gemeinte Wort oben.
/// <para>
/// Die Buchstaben des Wörterbuchs kommen einzeln dazu und gehen wieder weg, damit Wörter mit
/// gleichem Anfang die Rechnung teilen. Eine Zeile steht für den Anfang bis zu einem Buchstaben,
/// eine Spalte für so viele getippte.
/// </para>
/// </summary>
public sealed class SpellingDistance
{
    /// <summary>Längere Wörter aus dem Wörterbuch kommen nicht als Vorschlag.</summary>
    public const int LongestWord = 32;

    private const float Any = 1f;
    private const float Swapped = 0.7f;

    // Am Anfang eines Wortes vertut man sich seltener.
    private const float FirstLetter = 0.3f;

    // Wie es richtig ist, wie es getippt wird und wie schwer das wiegt. Gilt in beide Richtungen.
    private static readonly (string Right, string Typed, float Cost)[] Confusions =
    [
        ("v", "f", 0.3f), ("v", "w", 0.4f), ("f", "w", 0.6f), ("d", "t", 0.4f), ("b", "p", 0.4f), ("g", "k", 0.4f),
        ("b", "d", 0.5f), ("p", "q", 0.5f), ("m", "n", 0.6f), ("ä", "e", 0.3f), ("ä", "a", 0.3f), ("ö", "o", 0.3f),
        ("ü", "u", 0.3f), ("ü", "i", 0.5f), ("ö", "e", 0.5f), ("ü", "y", 0.4f), ("i", "y", 0.4f), ("i", "j", 0.5f),
        ("ß", "s", 0.2f), ("ß", "ss", 0.2f), ("ß", "z", 0.5f), ("s", "z", 0.5f), ("c", "k", 0.3f), ("z", "c", 0.5f),
        ("ie", "i", 0.3f), ("ih", "i", 0.3f), ("ih", "ie", 0.3f), ("ieh", "i", 0.4f), ("ieh", "ie", 0.3f), ("ei", "ai", 0.3f),
        ("ei", "ie", 0.5f), ("äu", "eu", 0.2f), ("eu", "oi", 0.4f), ("äu", "oi", 0.4f), ("ä", "ae", 0.1f), ("ö", "oe", 0.1f),
        ("ü", "ue", 0.1f), ("ck", "k", 0.3f), ("ck", "g", 0.5f), ("tz", "z", 0.3f), ("tz", "ts", 0.3f), ("z", "ts", 0.3f),
        ("tz", "s", 0.5f), ("chs", "x", 0.3f), ("chs", "ks", 0.3f), ("chs", "cks", 0.3f), ("x", "ks", 0.3f), ("cks", "x", 0.3f),
        ("qu", "kw", 0.3f), ("qu", "kv", 0.3f), ("ph", "f", 0.3f), ("th", "t", 0.3f), ("rh", "r", 0.3f), ("dt", "t", 0.3f),
        ("dt", "d", 0.4f), ("pf", "f", 0.4f), ("st", "scht", 0.3f), ("sp", "schp", 0.3f), ("sp", "schb", 0.4f), ("sp", "sb", 0.4f),
        ("sch", "ch", 0.5f), ("sch", "sh", 0.3f), ("sch", "s", 0.6f), ("ch", "g", 0.5f), ("ch", "h", 0.6f), ("ig", "ich", 0.3f),
        ("ng", "n", 0.6f), ("ng", "nk", 0.4f), ("nk", "ngk", 0.3f), ("er", "a", 0.5f), ("er", "r", 0.5f), ("en", "n", 0.5f),
        ("el", "l", 0.5f), ("r", "ra", 0.6f), ("ah", "a", 0.3f), ("äh", "ä", 0.3f), ("äh", "e", 0.4f), ("eh", "e", 0.3f),
        ("eh", "ä", 0.4f), ("oh", "o", 0.3f), ("öh", "ö", 0.3f), ("uh", "u", 0.3f), ("üh", "ü", 0.3f), ("aa", "ah", 0.3f),
        ("ee", "eh", 0.3f), ("oo", "oh", 0.3f), ("v", "ph", 0.4f), ("j", "ch", 0.7f), ("sch", "g", 0.7f),
        ("tion", "zion", 0.2f), ("tion", "tzion", 0.2f), ("tion", "tsion", 0.2f),
    ];

    private readonly record struct Confusion(string Right, string Typed, float Cost);

    // Nach dem letzten Buchstaben des richtigen Wortes sortiert, der beim Rechnen gerade dazukommt.
    private static readonly Dictionary<char, Confusion[]> ByLastLetter = Confusions
        .SelectMany(entry => new[] { new Confusion(entry.Right, entry.Typed, entry.Cost), new Confusion(entry.Typed, entry.Right, entry.Cost) })
        .GroupBy(entry => entry.Right[^1])
        .ToDictionary(group => group.Key, group => group.ToArray());

    // Womit eine Verwechslung aus mehreren Buchstaben anfängt, und was sie mindestens kostet.
    private static readonly Dictionary<string, float>.AlternateLookup<ReadOnlySpan<char>> Beginnings = Confusions
        .SelectMany(entry => new[] { (entry.Right, entry.Cost), (Right: entry.Typed, entry.Cost) })
        .SelectMany(entry => Enumerable.Range(1, entry.Right.Length - 1).Select(length => (Start: entry.Right[..length], entry.Cost)))
        .GroupBy(entry => entry.Start)
        .ToDictionary(group => group.Key, group => group.Min(entry => entry.Cost))
        .GetAlternateLookup<ReadOnlySpan<char>>();

    private const int LongestBeginning = 4;

    private readonly string typed;
    private readonly float[] rows;
    private readonly float[] lowest = new float[LongestWord + 1];
    private readonly char[] word = new char[LongestWord];
    private readonly int width;

    public SpellingDistance(string typed, float budget)
    {
        this.typed = typed.ToLowerInvariant();
        Budget = budget;
        width = typed.Length + 1;
        rows = new float[width * (LongestWord + 1)];
        for (var column = 1; column < width; column++)
            rows[column] = rows[column - 1] + Extra(column);
    }

    public float Budget { get; }

    /// <summary>So viele Buchstaben des Wortes sind schon dazugekommen.</summary>
    public int Depth { get; private set; }

    /// <summary>Der Abstand, wenn das Wort hier zu Ende ist.</summary>
    public float Total => rows[Depth * width + width - 1];

    /// <summary>Der nächste Buchstabe des Wortes, klein geschrieben.</summary>
    /// <returns>Ob es mit ihm noch nah genug werden kann.</returns>
    public bool Push(char letter)
    {
        word[Depth++] = letter;
        var row = rows.AsSpan(Depth * width, width);
        var above = rows.AsSpan((Depth - 1) * width, width);
        var missing = Missing(letter);

        row[0] = above[0] + missing;
        for (var column = 1; column < width; column++)
        {
            var same = typed[column - 1] == letter;
            var best = above[column - 1] + (same ? 0 : Any + (Depth == 1 && column == 1 ? FirstLetter : 0));
            if (!same)
            {
                best = Math.Min(best, above[column] + missing);
                best = Math.Min(best, row[column - 1] + Extra(column));
                if (Depth > 1 && column > 1 && typed[column - 2] == letter && typed[column - 1] == word[Depth - 2])
                    best = Math.Min(best, rows[(Depth - 2) * width + column - 2] + Swapped);
            }
            else
            {
                best = Math.Min(best, Math.Min(above[column] + missing, row[column - 1] + Extra(column)));
            }

            row[column] = best;
        }

        if (ByLastLetter.TryGetValue(letter, out var confusions))
        {
            foreach (var confusion in confusions)
                Apply(confusion, row);

            // Ein getippter Buchstabe zu viel kann auch hinter einer Verwechslung stehen.
            for (var column = 1; column < width; column++)
                row[column] = Math.Min(row[column], row[column - 1] + Extra(column));
        }

        var low = float.MaxValue;
        foreach (var cost in row)
            low = Math.Min(low, cost);
        lowest[Depth] = low;

        if (low <= Budget || (Depth > 0 && lowest[Depth - 1] + Swapped <= Budget))
            return true;

        // Hier ist es schon zu weit weg, aber eine angefangene Verwechslung setzt weiter oben an.
        for (var length = 1; length <= Math.Min(LongestBeginning, Depth); length++)
        {
            if (Beginnings.TryGetValue(word.AsSpan(Depth - length, length), out var cost) && lowest[Depth - length] + cost <= Budget)
                return true;
        }

        return false;
    }

    public void Pop() => Depth--;

    private void Apply(Confusion confusion, Span<float> row)
    {
        var (right, wrong, cost) = confusion;
        if (Depth < right.Length || !word.AsSpan(Depth - right.Length, right.Length).SequenceEqual(right))
            return;

        var from = (Depth - right.Length) * width;
        for (var column = wrong.Length; column < width; column++)
        {
            if (rows[from + column - wrong.Length] + cost < row[column]
                && typed.AsSpan(column - wrong.Length, wrong.Length).SequenceEqual(wrong))
            {
                row[column] = rows[from + column - wrong.Length] + cost;
            }
        }
    }

    // Ein Buchstabe des Wortes fehlt im Getippten, am ehesten die Hälfte eines doppelten.
    private float Missing(char letter) =>
        Depth > 1 && word[Depth - 2] == letter ? 0.3f
        : letter is 'h' or 'e' ? 0.7f
        : Any;

    // Ein getippter Buchstabe ist zu viel.
    private float Extra(int column) =>
        column > 1 && typed[column - 2] == typed[column - 1] ? 0.3f
        : typed[column - 1] is 'h' or 'e' ? 0.7f
        : Any;
}
