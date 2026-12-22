namespace RpCompanion.Models;

/// <param name="Insert">Was im Text landet.</param>
/// <param name="Label">Wie der Eintrag in der Liste heißt.</param>
/// <param name="Summary">Kurze Angabe daneben.</param>
/// <param name="Details">Ausführliche Erklärung, sonst leer.</param>
public sealed record Suggestion(string Insert, string Label, string Summary, string Details = "");

/// <summary>Ersetzt einen Abschnitt des Textes; der Cursor steht danach hinter dem Eingefügten.</summary>
public readonly record struct TextEdit(int Start, int Length, string Text)
{
    public int CaretAfter => Start + Text.Length;

    public string ApplyTo(string text) => text[..Start] + Text + text[(Start + Length)..];
}

/// <summary>
/// Ergänzt beim Schreiben Befehle und übersetzbare Begriffe. Befehle erscheinen von selbst,
/// Begriffe erst mit Tab. Tab setzt den ersten Vorschlag ein und geht danach reihum weiter, am
/// Ende wieder zum Getippten; Weitertippen nimmt den Vorschlag an. So braucht es weder
/// Pfeiltasten noch Enter, die im Chat schon eine Bedeutung haben.
/// </summary>
public sealed class InputCompletion(
    Func<string, IReadOnlyList<Suggestion>> findPhrases,
    Func<string, IReadOnlyList<Suggestion>> findCommands,
    Func<string, Suggestion?> explainCommand,
    Func<bool> showCommands)
{
    // So viele Wörter vor dem Cursor werden höchstens zusammen gesucht ("Guten Mor").
    private const int MaxWords = 4;

    private (string Text, int Caret)? seen;

    // Der zuletzt eingesetzte Vorschlag; solange sich nichts ändert, blättert Tab weiter.
    private (int Start, int Length, string Text, int Caret)? inserted;
    private string typed = string.Empty;

    public IReadOnlyList<Suggestion> Items { get; private set; } = [];

    /// <summary>Der eingesetzte Vorschlag, -1 solange keiner gewählt ist.</summary>
    public int Selected { get; private set; } = -1;

    /// <summary>
    /// Der Text nach Strg+Z oder Strg+Y. Solange er so bleibt, wird nichts ausgebessert: Sonst
    /// käme man beim Zurücknehmen nie an einem gelöschten Begriff vorbei.
    /// </summary>
    public string? Undone { get; set; }

    /// <summary>Die Erklärung, die gerade hilft: zum gewählten, einzigen oder fertig getippten Befehl.</summary>
    public Suggestion? Explained { get; private set; }

    public bool IsOpen => Items.Count > 0 || Explained is not null;

    /// <summary>In jedem Bild aufrufen, solange das Feld aktiv ist.</summary>
    public void Update(string text, int caret)
    {
        if (seen == (text, caret))
            return;

        seen = (text, caret);
        if (inserted is { } own && own.Text == text && own.Caret == caret)
            return;

        inserted = null;
        Selected = -1;
        var show = showCommands();
        Items = show && IsInCommand(text, caret) ? findCommands(text[..caret]) : [];
        Explained = Items.Count == 1 ? Items[0] : Items.Count == 0 && show ? Explain(text) : null;
    }

    public void Close()
    {
        seen = null;
        inserted = null;
        Items = [];
        Selected = -1;
        Explained = null;
    }

    /// <summary>Tab (1) oder Umschalt+Tab (-1).</summary>
    /// <returns>Was am Text zu ändern ist, null ohne passenden Vorschlag.</returns>
    public TextEdit? Step(string text, int caret, int direction)
    {
        if (inserted is { } own && own.Text == text && own.Caret == caret)
        {
            var next = Selected + direction;
            return Insert(text, own.Start, own.Length, next >= Items.Count ? -1 : next < -1 ? Items.Count - 1 : next);
        }

        // Mitten in einem Begriff entstünde einer im anderen.
        if (PhraseBook.IsInside(text, caret))
            return null;

        var (start, length, found) = Search(text, Math.Clamp(caret, 0, text.Length));
        if (found.Count == 0)
            return null;

        Items = found;
        typed = text.Substring(start, length);
        return Insert(text, start, length, direction > 0 ? 0 : found.Count - 1);
    }

    /// <summary>Ein Klick auf einen Eintrag der Liste.</summary>
    public TextEdit? Pick(string text, int index)
    {
        if (index < 0 || index >= Items.Count)
            return null;

        // Ohne Tab ist nur die Befehlsliste offen.
        return inserted is { } own && own.Text == text
            ? Insert(text, own.Start, own.Length, index)
            : Insert(text, 0, CommandLength(text), index);
    }

    // Vorschlag -1 ist das, was vorher dastand.
    private TextEdit Insert(string text, int start, int length, int index)
    {
        var edit = new TextEdit(start, length, index < 0 ? typed : Items[index].Insert);
        var result = edit.ApplyTo(text);

        Selected = index;
        Explained = index >= 0 && Items[index].Details.Length > 0 ? Items[index] : null;
        inserted = (start, edit.Text.Length, result, edit.CaretAfter);
        return edit;
    }

    private (int Start, int Length, IReadOnlyList<Suggestion> Found) Search(string text, int caret)
    {
        if (IsInCommand(text, caret))
            return (0, CommandLength(text), findCommands(text[..caret]));

        // Das Längste zuerst: "Guten Mor" trifft genauer als "Mor".
        foreach (var start in WordStarts(text, caret))
        {
            var found = findPhrases(text[start..caret]);
            if (found.Count > 0)
                return (start, caret - start, found);
        }

        return (caret, 0, []);
    }

    private static IEnumerable<int> WordStarts(string text, int caret)
    {
        var starts = new List<int>();
        var position = caret;
        while (position > 0 && starts.Count < MaxWords)
        {
            var end = position;
            while (position > 0 && text[position - 1] is not (' ' or PhraseBook.Close))
                position--;

            // Zwei Leerzeichen hintereinander oder ein fertiger Begriff: Dort ist Schluss.
            if (position == end)
                break;

            starts.Add(position);
            if (position == 0 || text[position - 1] == PhraseBook.Close)
                break;

            position--;
        }

        // Anführungszeichen und Sternchen vor dem Wort gehören nicht zur Suche.
        starts.Reverse();
        foreach (var start in starts)
        {
            yield return start;

            var word = start;
            while (word < caret && !char.IsLetterOrDigit(text[word]))
                word++;

            if (word > start && word < caret)
                yield return word;
        }
    }

    private static bool IsInCommand(string text, int caret) =>
        caret > 0 && text.StartsWith('/') && caret <= CommandLength(text);

    private static int CommandLength(string text) => text.IndexOf(' ') is >= 0 and var space ? space : text.Length;

    // Bei Befehlen mit Text, etwa /sagen, stünde die Erklärung nur im Weg.
    private Suggestion? Explain(string text)
    {
        var length = CommandLength(text);
        return text.StartsWith('/') && length < text.Length && !MessageSplitter.IsChatCommand(text[..length])
            ? explainCommand(text[..length])
            : null;
    }
}
