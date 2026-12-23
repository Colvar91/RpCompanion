using System.Collections.Concurrent;
using System.Text;

namespace RpCompanion.Models;

/// <summary>Ein Begriff aus dem Übersetzungswörterbuch des Spiels.</summary>
/// <param name="Group">Gruppe, wie sie das Spiel nummeriert.</param>
/// <param name="Key">Nummer innerhalb der zugehörigen Tabelle.</param>
/// <param name="Text">In der Sprache des Spiels.</param>
/// <param name="Category">Name der Gruppe, etwa "Begrüßung".</param>
/// <param name="Alias">Zweites Suchwort, das das Spiel mitliefert; meist leer.</param>
public sealed record Phrase(uint Group, uint Key, string Text, string Category, string Alias = "")
{
    /// <summary>Ganze Sätze und Wörter; ab hier folgen Namen aus anderen Tabellen.</summary>
    public bool IsSentence => Group < 49;
}

/// <summary>Eine Gruppe des Wörterbuchs, etwa "Begrüßung", mit allen Begriffen in der Reihenfolge des Spiels.</summary>
public sealed record PhraseCategory(string Name, IReadOnlyList<Phrase> Phrases);

/// <summary>
/// Das Übersetzungswörterbuch. Im Entwurf steht ein Begriff lesbar zwischen den beiden
/// Klammersymbolen des Spiels; erst beim Senden wird daraus die Nummer, die jeder Empfänger
/// in seiner eigenen Sprache liest.
/// </summary>
public sealed class PhraseBook
{
    /// <summary>Die Klammern um übersetzte Begriffe, aus der Schrift des Spiels.</summary>
    public const char Open = '\uE040';
    public const char Close = '\uE041';

    public static readonly PhraseBook Empty = new([]);

    private readonly IReadOnlyList<Phrase> phrases;

    // Gelesen wird beim Senden, geschrieben beim Aussuchen.
    private readonly ConcurrentDictionary<string, Phrase> byText = new(StringComparer.Ordinal);

    public PhraseBook(IReadOnlyList<Phrase> phrases)
    {
        this.phrases = phrases;

        // Gleiche Texte kommen vor (Kommandos mehrerer Jobs); der erste genügt.
        foreach (var phrase in phrases)
            byText.TryAdd(phrase.Text, phrase);

        Categories =
        [
            .. phrases
                .Where(phrase => phrase.Category.Length > 0)
                .GroupBy(phrase => phrase.Group)
                .Select(group => new PhraseCategory(group.First().Category, [.. group.DistinctBy(phrase => phrase.Text)])),
        ];
    }

    public int Count => phrases.Count;

    /// <summary>Alle Gruppen zum Blättern, in der Reihenfolge des Spiels.</summary>
    public IReadOnlyList<PhraseCategory> Categories { get; }

    /// <summary>
    /// Merkt sich, welcher von mehreren gleichlautenden Begriffen gemeint ist: "Karte" gibt es
    /// als Landkarte und als Spielkarte, und in anderen Sprachen sind das verschiedene Wörter.
    /// </summary>
    public void Prefer(Phrase phrase) => byText[phrase.Text] = phrase;

    public static string Mark(string text) => $"{Open}{text}{Close}";

    /// <summary>
    /// Begriffe zu einem angefangenen Wort: zuerst, was so beginnt, dann was ein so
    /// beginnendes Wort enthält; Sätze vor Namen, Kurzes vor Langem.
    /// </summary>
    public IReadOnlyList<Phrase> Find(string query, int limit)
    {
        query = query.Trim();
        if (query.Length == 0)
            return [];

        return
        [
            .. phrases
                .Select(phrase => (Phrase: phrase, Rank: Rank(phrase, query)))
                .Where(match => match.Rank < int.MaxValue)
                .OrderBy(match => match.Rank)
                .ThenBy(match => match.Phrase.IsSentence ? 0 : 1)
                .ThenBy(match => match.Phrase.Text.Length)
                .ThenBy(match => match.Phrase.Text, StringComparer.OrdinalIgnoreCase)
                .Select(match => match.Phrase)
                .DistinctBy(phrase => phrase.Text)
                .Take(limit),
        ];
    }

    private static int Rank(Phrase phrase, string query)
    {
        if (phrase.Text.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            return 0;

        if (phrase.Alias.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            return 1;

        // Ein einzelner Buchstabe träfe mitten im Text fast alles.
        if (query.Length < 2)
            return int.MaxValue;

        for (var at = phrase.Text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
             at > 0;
             at = phrase.Text.IndexOf(query, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            if (!char.IsLetterOrDigit(phrase.Text[at - 1]))
                return 2;
        }

        return int.MaxValue;
    }

    public static bool HasPhrase(string text) => text.Contains(Open) || text.Contains(Close);

    /// <summary>Liegt die Stelle zwischen den Klammern eines Begriffs? Dort darf nicht geteilt werden.</summary>
    public static bool IsInside(string text, int index)
    {
        if (index <= 0)
            return false;

        var open = text.LastIndexOf(Open, index - 1);
        return open >= 0 && text.IndexOf(Close, open) is var close && close >= index;
    }

    /// <summary>
    /// Löscht die Rücktaste eine Klammer, geht der ganze Begriff mit: Er ist ein Stück, und ein
    /// Rest ohne Klammer wäre nicht mehr übersetzbar.
    /// </summary>
    /// <returns>Was noch zu löschen ist, null wenn alles in Ordnung ist.</returns>
    public static TextEdit? Repair(string text, int caret)
    {
        var before = caret > 0 ? text.LastIndexOfAny([Open, Close], caret - 1) : -1;
        var after = caret < text.Length ? text.IndexOfAny([Open, Close], caret) : -1;
        var opened = before >= 0 && text[before] == Open;
        var closes = after >= 0 && text[after] == Close;
        if (opened != closes)
        {
            return opened
                ? new TextEdit(before, caret - before, string.Empty)
                : new TextEdit(caret, after + 1 - caret, string.Empty);
        }

        // Anderswo im Text verschwindet nur die einzelne Klammer, die Wörter bleiben.
        return Unpaired(text) is >= 0 and var at ? new TextEdit(at, 1, string.Empty) : null;
    }

    /// <summary>Die erste Klammer ohne Gegenstück, sonst -1.</summary>
    private static int Unpaired(string text)
    {
        var open = -1;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == Open)
            {
                if (open >= 0)
                    return open;

                open = i;
            }
            else if (text[i] == Close)
            {
                if (open < 0)
                    return i;

                open = -1;
            }
        }

        return open;
    }

    /// <summary>Was an das Spiel geht: Text in UTF-8, bekannte Begriffe als Nummer.</summary>
    public byte[] Encode(string text)
    {
        var bytes = new List<byte>(text.Length + 16);
        Read(
            text,
            plain => bytes.AddRange(Encoding.UTF8.GetBytes(plain)),
            phrase => bytes.AddRange(Payload(phrase)));

        return [.. bytes];
    }

    /// <summary>Der Text ohne die Begriffe, um zu prüfen, ob das Spiel den Rest erlaubt.</summary>
    public string WithoutPhrases(string text)
    {
        var result = new StringBuilder(text.Length);
        Read(text, plain => result.Append(plain), _ => { });
        return result.ToString();
    }

    private void Read(string text, Action<string> onText, Action<Phrase> onPhrase)
    {
        var position = 0;
        while (position < text.Length)
        {
            var open = text.IndexOf(Open, position);
            var close = open < 0 ? -1 : text.IndexOf(Close, open);
            if (close < 0)
            {
                // Einzelne Klammern erlaubt das Spiel nicht.
                onText(Clean(text[position..]));
                return;
            }

            if (open > position)
                onText(Clean(text[position..open]));

            // Aus dem Chat kopierte Begriffe haben innen Leerzeichen. Unbekannte (aus einer
            // anderen Sprache) gehen als gewöhnlicher Text raus.
            var inner = text[(open + 1)..close].Trim();
            if (byText.TryGetValue(inner, out var phrase))
                onPhrase(phrase);
            else
                onText(Clean(inner));

            position = close + 1;
        }

        static string Clean(string part) =>
            part.Replace(Open.ToString(), string.Empty).Replace(Close.ToString(), string.Empty);
    }

    /// <summary>Steuerzeichen 0x2E mit Gruppe und Nummer, wie das Spiel es selbst verschickt.</summary>
    private static IEnumerable<byte> Payload(Phrase phrase)
    {
        byte[] body = [.. Number(phrase.Group - 1), .. Number(phrase.Key)];
        return [0x02, 0x2E, (byte)(body.Length + 1), .. body, 0x03];
    }

    // Kleine Zahlen als ein Byte, größere mit einem Kopf, der sagt, welche Bytes folgen.
    private static byte[] Number(uint value)
    {
        if (value < 0xCF)
            return [(byte)(value + 1)];

        var flags = 0;
        var bytes = new List<byte>();
        for (var shift = 24; shift >= 0; shift -= 8)
        {
            flags <<= 1;
            if ((byte)(value >> shift) is not 0 and var part)
            {
                flags |= 1;
                bytes.Add(part);
            }
        }

        return [(byte)(0xF0 + flags - 1), .. bytes];
    }
}
