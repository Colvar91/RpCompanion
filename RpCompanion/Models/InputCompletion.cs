using RpCompanion.Localization;

namespace RpCompanion.Models;

/// <param name="Insert">Was im Text landet.</param>
/// <param name="Label">Wie der Eintrag in der Liste heißt.</param>
/// <param name="Summary">Kurze Angabe daneben.</param>
/// <param name="Details">Ausführliche Erklärung, sonst leer.</param>
public sealed record Suggestion(string Insert, string Label, string Summary, string Details = "")
{
    /// <summary>Der übersetzbare Begriff hinter dem Eintrag, sonst null.</summary>
    public Phrase? Phrase { get; init; }

    /// <summary>Die Kategorie, die der Eintrag öffnet, sonst null.</summary>
    public PhraseCategory? Category { get; init; }

    /// <summary>Die Änderung, wenn sie nicht das angefangene Wort betrifft, sondern ein falsch geschriebenes.</summary>
    public TextEdit? Correction { get; init; }

    /// <summary>Das Wort, das sich die Rechtschreibhilfe als richtig merken soll, sonst null.</summary>
    public string? Learn { get; init; }
}

/// <summary>Ersetzt einen Abschnitt des Textes; der Cursor steht danach hinter dem Eingefügten.</summary>
public readonly record struct TextEdit(int Start, int Length, string Text)
{
    public int CaretAfter => Start + Text.Length;

    public string ApplyTo(string text) => text[..Start] + Text + text[(Start + Length)..];
}

/// <summary>
/// Ergänzt beim Schreiben Befehle und übersetzbare Begriffe und verbessert falsch Geschriebenes.
///
/// Begriffe wie im Spiel: Tab öffnet die Liste zum angefangenen Wort oder, ohne Wort, alle
/// Kategorien. Der Text ändert sich erst, wenn etwas übernommen wird; Weitertippen grenzt ein.
///
/// Ist die Rechtschreibhilfe an und das Wort unbekannt, stehen darüber die Verbesserungen.
///
/// Befehle erscheinen von selbst. Tab setzt den ersten ein und geht danach reihum weiter, am
/// Ende wieder zum Getippten. Pfeiltasten und Enter behalten hier ihre Bedeutung im Chat.
/// </summary>
public sealed class InputCompletion(
    Func<PhraseBook> phrases,
    Func<string, IReadOnlyList<Suggestion>> findCommands,
    Func<string, Suggestion?> explainCommand,
    Func<bool> showCommands,
    Func<SpellChecker?>? spelling = null)
{
    private const int MaxCorrections = 5;

    /// <summary>So viele Treffer zeigt eine Suche höchstens.</summary>
    public const int Limit = 60;

    /// <summary>So viele Einträge sind gleichzeitig zu sehen.</summary>
    public const int MaxRows = 8;

    // So viele Wörter vor dem Cursor werden höchstens zusammen gesucht ("Guten Mor").
    private const int MaxWords = 4;

    private (string Text, int Caret)? seen;

    // Der zuletzt eingesetzte Befehl; solange sich nichts ändert, blättert Tab weiter.
    private (int Start, int Length, string Text, int Caret)? inserted;
    private string typed = string.Empty;

    // Wo der ausgesuchte Begriff hinkommt; null, solange keine Liste mit Begriffen offen ist.
    private PhraseSpot? spot;

    // Ohne Wort geöffnet: Dann führt der Weg zurück zu den Kategorien.
    private bool browsing;
    private PhraseCategory? category;
    private (string Text, TextEdit Edit)? accepted;
    private int? requested;

    /// <summary>Die Rechtschreibhilfe; null, wenn sie aus ist.</summary>
    public SpellChecker? Spelling => spelling?.Invoke();

    public IReadOnlyList<Suggestion> Items { get; private set; } = [];

    /// <summary>Der gewählte Eintrag, -1 solange keiner gewählt ist.</summary>
    public int Selected { get; private set; } = -1;

    /// <summary>Der oberste sichtbare Eintrag.</summary>
    public int First { get; private set; }

    /// <summary>
    /// Der Text nach Strg+Z oder Strg+Y. Solange er so bleibt, wird nichts ausgebessert: Sonst
    /// käme man beim Zurücknehmen nie an einem gelöschten Begriff vorbei.
    /// </summary>
    public string? Undone { get; set; }

    /// <summary>Die Erklärung, die gerade hilft: zum gewählten, einzigen oder fertig getippten Befehl.</summary>
    public Suggestion? Explained { get; private set; }

    public bool IsOpen => Items.Count > 0 || Explained is not null;

    /// <summary>
    /// Eine Liste mit Begriffen oder Kategorien ist offen. Pfeiltasten, Enter und Escape gehören
    /// dann ihr und nicht dem Textfeld.
    /// </summary>
    public bool ChoosesPhrase => spot is not null;

    public bool ShowsCategories => ChoosesPhrase && browsing && category is null;

    /// <summary>In jedem Bild aufrufen, solange das Feld aktiv ist.</summary>
    public void Update(string text, int caret)
    {
        if (seen == (text, caret))
            return;

        var follows = Follow(text, caret);
        seen = (text, caret);
        if (follows)
            return;

        if (inserted is { } own && own.Text == text && own.Caret == caret)
            return;

        inserted = null;
        var show = showCommands();
        SetItems(show && IsInCommand(text, caret) ? findCommands(text[..caret]) : [], selected: -1);
        Explained = Items.Count == 1 ? Items[0] : Items.Count == 0 && show ? Explain(text) : null;
    }

    public void Close()
    {
        seen = null;
        inserted = null;
        spot = null;
        category = null;
        accepted = null;
        requested = null;
        SetItems([], selected: -1);
        Explained = null;
    }

    /// <summary>
    /// Ein Rechtsklick auf ein unterstrichenes Wort: Der Cursor soll dahinter, dann öffnet sich
    /// die Liste. Das Textfeld holt sich die Stelle mit <see cref="TakeRequest"/>.
    /// </summary>
    public void RequestAt(UnknownWord word)
    {
        Close();
        requested = word.End;
    }

    public bool HasRequest => requested is not null;

    /// <summary>Liefert einmalig, wohin der Cursor nach <see cref="RequestAt"/> soll.</summary>
    public int? TakeRequest()
    {
        var taken = requested;
        requested = null;
        return taken;
    }

    /// <summary>Tab (1) oder Umschalt+Tab (-1).</summary>
    /// <returns>Was am Text zu ändern ist; bei Begriffen null, dort öffnet sich nur die Liste.</returns>
    public TextEdit? Step(string text, int caret, int direction)
    {
        if (Follow(text, caret))
        {
            Move(direction);
            return null;
        }

        if (inserted is { } own && own.Text == text && own.Caret == caret)
        {
            var next = Selected + direction;
            return Insert(text, own.Start, own.Length, next >= Items.Count ? -1 : next < -1 ? Items.Count - 1 : next);
        }

        // Mitten in einem Begriff entstünde einer im anderen.
        caret = Math.Clamp(caret, 0, text.Length);
        if (PhraseBook.IsInside(text, caret))
            return null;

        if (!IsInCommand(text, caret))
        {
            OpenPhrases(text, caret);
            AddCorrections(text, caret);
            return null;
        }

        var found = findCommands(text[..caret]);
        if (found.Count == 0)
            return null;

        SetItems(found, selected: -1);
        typed = text[..CommandLength(text)];
        return Insert(text, 0, typed.Length, direction > 0 ? 0 : found.Count - 1);
    }

    /// <summary>Pfeil runter (1) oder hoch (-1); hinter dem letzten geht es oben weiter.</summary>
    public void Move(int direction)
    {
        if (ChoosesPhrase && Items.Count > 0)
            Select(Selected < 0 && direction < 0 ? Items.Count - 1 : (Selected + direction + Items.Count) % Items.Count);
    }

    /// <summary>Bild runter (1) oder hoch (-1).</summary>
    public void Page(int direction)
    {
        if (ChoosesPhrase && Items.Count > 0)
            Select(Math.Clamp(Selected + direction * MaxRows, 0, Items.Count - 1));
    }

    /// <summary>Das Mausrad. Der gewählte Begriff bleibt dabei im Bild, damit Enter nichts Unsichtbares übernimmt.</summary>
    public void Scroll(int rows)
    {
        First = Math.Clamp(First + rows, 0, Math.Max(0, Items.Count - MaxRows));
        if (ChoosesPhrase && Selected >= 0)
            Selected = Math.Clamp(Selected, First, Math.Min(First + MaxRows, Items.Count) - 1);
    }

    /// <summary>
    /// Enter: übernimmt den gewählten Begriff oder öffnet die gewählte Kategorie. Die Änderung
    /// holt sich das Textfeld mit <see cref="TakeAccepted"/>.
    /// </summary>
    public void Accept()
    {
        // Ohne Verbesserung ist nichts gewählt; dann geht nur die Liste zu.
        var text = spot?.Text;
        if (Selected < 0)
            Close();
        else if (Choose(Selected) is { } edit)
            accepted = (text!, edit);
    }

    public bool HasAccepted => accepted is not null;

    /// <summary>Liefert einmalig, was nach <see cref="Accept"/> am Text zu ändern ist.</summary>
    public TextEdit? TakeAccepted(string text)
    {
        var taken = accepted;
        accepted = null;
        return taken is { } own && own.Text == text ? own.Edit : null;
    }

    /// <summary>Escape: aus einer Kategorie zurück zur Übersicht, sonst schließt sich die Liste.</summary>
    public void Back()
    {
        if (category is { } left)
            ShowCategories(left);
        else if (ChoosesPhrase)
            Close();
    }

    /// <summary>Ein Klick auf einen Eintrag der Liste.</summary>
    /// <returns>Was am Text zu ändern ist; null auch dann, wenn sich eine Kategorie geöffnet hat.</returns>
    public TextEdit? Pick(string text, int index)
    {
        if (index < 0 || index >= Items.Count)
            return null;

        if (spot is { } at)
            return at.Text == text ? Choose(index) : null;

        // Ohne Tab ist nur die Befehlsliste offen.
        return inserted is { } own && own.Text == text
            ? Insert(text, own.Start, own.Length, index)
            : Insert(text, 0, CommandLength(text), index);
    }

    private void SetItems(IReadOnlyList<Suggestion> items, int selected)
    {
        Items = items;
        First = 0;
        Select(selected);
    }

    private void Select(int index)
    {
        Selected = index;
        if (index >= 0)
            First = Math.Clamp(First, Math.Max(0, index - MaxRows + 1), index);
    }

    // Vorschlag -1 ist das, was vorher dastand.
    private TextEdit Insert(string text, int start, int length, int index)
    {
        var edit = new TextEdit(start, length, index < 0 ? typed : Items[index].Insert);
        var result = edit.ApplyTo(text);

        Select(index);
        Explained = index >= 0 && Items[index].Details.Length > 0 ? Items[index] : null;
        inserted = (start, edit.Text.Length, result, edit.CaretAfter);
        return edit;
    }

    /// <summary>Das angefangene Wort und was davor und dahinter steht.</summary>
    private sealed record PhraseSpot(string Before, string Typed, string After)
    {
        public string Text => Before + Typed + After;

        public int Caret => Before.Length + Typed.Length;
    }

    /// <summary>Öffnet die Liste zum Wort vor dem Cursor, ohne Wort die Kategorien.</summary>
    private void OpenPhrases(string text, int caret)
    {
        // Das Längste zuerst: "Guten Mor" trifft genauer als "Mor".
        foreach (var start in WordStarts(text, caret))
        {
            if (Search(new PhraseSpot(text[..start], text[start..caret], text[caret..])))
            {
                browsing = false;
                return;
            }
        }

        if (HasWord(text, caret) || phrases().Categories.Count == 0)
            return;

        spot = new PhraseSpot(text[..caret], string.Empty, text[caret..]);
        browsing = true;
        ShowCategories(null);
    }

    /// <summary>Stellt die Verbesserungen für das Wort am Cursor an den Anfang der Liste.</summary>
    private void AddCorrections(string text, int caret)
    {
        if (Spelling is not { } checker || FindMistake(checker, text, caret) is not { } word)
            return;

        var wrong = text.Substring(word.Start, word.Length);
        var end = Math.Max(word.End, caret);
        List<Suggestion> items =
        [
            .. checker.Suggest(wrong, MaxCorrections).Select(right => new Suggestion(right, right, string.Empty)
            {
                Correction = new TextEdit(word.Start, end - word.Start, right + text[word.End..end]),
            }),
        ];
        var found = items.Count > 0;
        items.Add(new Suggestion(string.Empty, L.LearnWord(wrong), string.Empty) { Learn = wrong });

        // Nach dem Leerzeichen hinter dem Wort wären es sonst alle Kategorien.
        if (ChoosesPhrase && !browsing)
            items.AddRange(Items);

        spot = new PhraseSpot(text[..word.Start], text[word.Start..caret], text[caret..]);
        browsing = false;
        category = null;
        Explained = null;
        SetItems(items, selected: found ? 0 : -1);
    }

    /// <summary>Das unbekannte Wort, in dem oder hinter dem der Cursor steht; ein Leerzeichen oder Satzzeichen darf dazwischen sein.</summary>
    private static UnknownWord? FindMistake(SpellChecker checker, string text, int caret)
    {
        foreach (var word in checker.Check(text))
        {
            if (word.Start < caret && caret <= word.End + 2
                && !text[word.End..Math.Max(word.End, caret)].Any(char.IsLetterOrDigit))
            {
                return word;
            }
        }

        return null;
    }

    private bool Search(PhraseSpot at)
    {
        var found = phrases().Find(at.Typed, Limit);
        if (found.Count == 0)
            return false;

        spot = at;
        category = null;
        Explained = null;
        SetItems([.. found.Select(phrase => Describe(phrase, phrase.Category))], selected: 0);
        return true;
    }

    private void ShowCategories(PhraseCategory? selected)
    {
        List<PhraseCategory> all = [.. phrases().Categories];
        category = null;
        Explained = null;
        SetItems(
            [.. all.Select(entry => new Suggestion(string.Empty, entry.Name, entry.Phrases.Count.ToString()) { Category = entry })],
            selected: selected is null ? 0 : Math.Max(0, all.IndexOf(selected)));
    }

    private static Suggestion Describe(Phrase phrase, string summary) =>
        new(PhraseBook.Mark(phrase.Text), phrase.Text, summary) { Phrase = phrase };

    private TextEdit? Choose(int index)
    {
        if (spot is not { } at || index < 0 || index >= Items.Count)
            return null;

        if (Items[index].Category is { } opened)
        {
            category = opened;
            SetItems([.. opened.Phrases.Select(phrase => Describe(phrase, string.Empty))], selected: 0);
            return null;
        }

        if (Items[index].Learn is { } word)
        {
            Close();
            Spelling?.Learn(word);
            return null;
        }

        if (Items[index].Phrase is { } phrase)
            phrases().Prefer(phrase);

        var edit = Items[index].Correction ?? new TextEdit(at.Before.Length, at.Typed.Length, Items[index].Insert);
        Close();
        return edit;
    }

    /// <summary>
    /// Die offene Liste folgt dem Getippten. Ein Leerzeichen, ein verschobener Cursor oder eine
    /// Änderung an anderer Stelle schließt sie: Dann schreibt jemand einfach weiter.
    /// </summary>
    /// <returns>Ob die Liste noch offen ist.</returns>
    private bool Follow(string text, int caret)
    {
        if (spot is not { } at)
            return false;

        if (at.Text == text && at.Caret == caret)
            return true;

        if (caret >= at.Before.Length && caret == text.Length - at.After.Length
            && text.StartsWith(at.Before, StringComparison.Ordinal) && text.EndsWith(at.After, StringComparison.Ordinal))
        {
            var now = at with { Typed = text[at.Before.Length..caret] };
            if (now.Typed.Length == 0 && browsing)
            {
                spot = now;
                ShowCategories(null);
                return true;
            }

            if (now.Typed.Length > 0 && !char.IsWhiteSpace(now.Typed[^1]) && Search(now))
                return true;
        }

        Close();
        return false;
    }

    /// <summary>Steht direkt vor dem Cursor ein Wort? Satzzeichen wie * oder " zählen nicht.</summary>
    private static bool HasWord(string text, int caret)
    {
        while (caret > 0 && text[caret - 1] is not (' ' or PhraseBook.Close))
        {
            if (char.IsLetterOrDigit(text[--caret]))
                return true;
        }

        return false;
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
