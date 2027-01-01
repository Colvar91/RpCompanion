namespace RpCompanion.Models;

/// <summary>Eine Stelle im Verlauf: vor welchem Zeichen welcher Nachricht.</summary>
/// <param name="Id">Nummer der Nachricht. Sie bleibt dieselbe, auch wenn ein Block noch wächst.</param>
public readonly record struct TextPosition(long Id, int Index) : IComparable<TextPosition>
{
    public int CompareTo(TextPosition other) =>
        Id != other.Id ? Id.CompareTo(other.Id) : Index.CompareTo(other.Index);
}

/// <summary>
/// Der mit der Maus markierte Text, auch über mehrere Nachrichten. Gemerkt sind nur die beiden
/// Enden: Was dazwischen steht, kann wachsen oder oben aus dem Verlauf fallen.
/// </summary>
public sealed class TextSelection
{
    private TextPosition anchor;
    private TextPosition caret;

    public bool IsEmpty => anchor == caret;

    public void Clear() => anchor = caret = default;

    public void Select(TextPosition from, TextPosition to) => (anchor, caret) = (from, to);

    /// <summary>Zieht das bewegliche Ende hierher; das andere bleibt, wo die Maus gedrückt wurde.</summary>
    public void Extend(TextPosition to) => caret = to;

    /// <summary>Welcher Teil einer Nachricht markiert ist; gleiche Zahlen, wenn keiner.</summary>
    /// <param name="length">Wie lang ihr Text gerade ist.</param>
    public (int Start, int End) RangeIn(long id, int length)
    {
        var (first, last) = anchor.CompareTo(caret) <= 0 ? (anchor, caret) : (caret, anchor);
        if (IsEmpty || id < first.Id || id > last.Id)
            return (0, 0);

        return (
            id == first.Id ? Math.Min(first.Index, length) : 0,
            id == last.Id ? Math.Min(last.Index, length) : length);
    }

    /// <summary>Der markierte Text, jede Nachricht in einer eigenen Zeile.</summary>
    /// <param name="entries">Die gezeigten Nachrichten der Reihe nach.</param>
    /// <param name="textOf">Der Text einer Nachricht, genau wie er angezeigt wird.</param>
    public string TextIn(IEnumerable<ChatEntry> entries, Func<ChatEntry, string> textOf)
    {
        var parts = new List<string>();
        foreach (var entry in entries)
        {
            // Erst die Nummer: Den Text aller anderen Nachrichten braucht dafür niemand.
            if (RangeIn(entry.Id, int.MaxValue) is var (from, to) && from == to)
                continue;

            var text = textOf(entry);
            var (start, end) = RangeIn(entry.Id, text.Length);

            // Begann das Ziehen hinter dem letzten Zeichen, bleibt von der Nachricht nichts.
            if (end > start)
                parts.Add(text[start..end]);
        }

        // Windows-Zeilenwechsel, damit ihn jedes Programm beim Einfügen versteht.
        return string.Join('\n', parts).ReplaceLineEndings("\r\n");
    }

    /// <summary>Das Wort an dieser Stelle; gleiche Zahlen, wenn dort keins steht.</summary>
    public static (int Start, int End) WordAt(string text, int index)
    {
        var start = Math.Clamp(index, 0, text.Length);
        var end = start;
        while (start > 0 && IsInWord(text[start - 1]))
            start--;
        while (end < text.Length && IsInWord(text[end]))
            end++;

        return (start, end);
    }

    private static bool IsInWord(char letter) => char.IsLetterOrDigit(letter) || letter is '\'' or '’';
}
