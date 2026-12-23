using System.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Übersetzungswörterbuch, Befehlshilfe und das Ergänzen beim Schreiben.</summary>
public static class CompletionTests
{
    private const char Open = PhraseBook.Open;
    private const char Close = PhraseBook.Close;

    private static readonly PhraseBook Book = new(
    [
        new Phrase(2, 202, "Guten Morgen!", "Begrüßung"),
        new Phrase(2, 203, "Hallo!", "Begrüßung", "hi"),
        new Phrase(2, 216, "Bis morgen!", "Begrüßung"),
        new Phrase(2, 227, "Gut gemacht!", "Begrüßung"),
        new Phrase(51, 28, "Limsa Lominsa", "Orte"),
        new Phrase(56, 16152, "Überstrahlung", "Kommandos"),
        new Phrase(56, 16153, "Überstrahlung", "Kommandos"),
        new Phrase(57, 100001, "Bearbeiten", "Handwerk"),
        new Phrase(56, 256, "Halle", "Kommandos"),
    ]);

    private static readonly CommandList Commands = new(
    [
        new CommandEntry(["/sagen", "/say", "/s"], "/sagen, /say, /s\nVERWENDUNG:\n/sagen [Nachr.]\n→ Spricht in der Nähe. Nur dort.\n>>Unterbefehl:"),
        new CommandEntry(["/sitzen", "/sit"], "/sitzen, /sit\n→ Setzt sich hin."),
        new CommandEntry(["/rpchat"], "Öffnet den Chat"),
    ]);

    public static void Run()
    {
        Find();
        Encode();
        Splitting();
        Repair();
        Help();
        Tabbing();
        Choosing();
        Typing();
        Browsing();
        SameText();
        Scrolling();
        Commanding();
        LocalCommands();
    }

    private static string Found(string query) => string.Join("|", Book.Find(query, 10).Select(phrase => phrase.Text));

    private static void Find()
    {
        Check.Equal("Wörterbuch: Anfang, Sätze vor Namen", Found("hal"), "Hallo!|Halle");
        Check.Equal("Wörterbuch: Anfang vor Wort mittendrin", Found("mor"), "Bis morgen!|Guten Morgen!");
        Check.Equal("Wörterbuch: Kurzes zuerst", Found("gut"), "Gut gemacht!|Guten Morgen!");
        Check.Equal("Wörterbuch: Suchwort des Spiels", Found("hi"), "Hallo!");
        Check.Equal("Wörterbuch: Umlaut, Doppeltes einmal", Found("über"), "Überstrahlung");
        Check.Equal("Wörterbuch: zweites Wort", Found("lominsa"), "Limsa Lominsa");
        Check.Equal("Wörterbuch: mitten im Wort nicht", Found("msa"), string.Empty);
        Check.Equal("Wörterbuch: leer", Found("  "), string.Empty);
        Check.Equal("Wörterbuch: Grenze", Book.Find("g", 1).Count, 1);

        // Apostroph, Akzent und Bindestrich lässt man beim Tippen gern weg.
        var places = new PhraseBook(
        [
            new Phrase(51, 40, "Ul'dah - Steppe", "Orte"),
            new Phrase(51, 41, "Forêt d’Élan", "Orte"),
            new Phrase(51, 42, "Mogry-Post", "Orte"),
            new Phrase(51, 43, "ビギナー", "Orte"),
            new Phrase(51, 44, "Udo", "Orte"),
        ]);
        string Place(string query) => string.Join("|", places.Find(query, 10).Select(phrase => phrase.Text));
        Check.Equal("Wörterbuch: ohne Apostroph", Place("uldah"), "Ul'dah - Steppe");
        Check.Equal("Wörterbuch: mit Apostroph", Place("ul'dah"), "Ul'dah - Steppe");
        Check.Equal("Wörterbuch: anderer Apostroph", Place("ul’dah"), "Ul'dah - Steppe");
        Check.Equal("Wörterbuch: ohne Akzent", Place("foret d'elan"), "Forêt d’Élan");
        Check.Equal("Wörterbuch: ohne Akzent mittendrin", Place("elan"), "Forêt d’Élan");
        Check.Equal("Wörterbuch: ohne Bindestrich", Place("mogry post"), "Mogry-Post");
        Check.Equal("Wörterbuch: zweites Wort nach dem Bindestrich", Place("post"), "Mogry-Post");
        Check.Equal("Wörterbuch: genau Getipptes zuerst", Place("u"), "Udo|Ul'dah - Steppe");
        Check.Equal("Wörterbuch: Japanisch unverändert", Place("ヒキナ"), string.Empty);
        Check.Equal("Wörterbuch: nur ein Apostroph", Place("'"), string.Empty);

        // Gleich geschrieben, aber in anderen Sprachen nicht dasselbe: Die Kategorie zeigt, was gemeint ist.
        var maps = new PhraseBook(
        [
            new Phrase(17, 5, "Karte", "System"), new Phrase(25, 9, "Karte", "Gold Saucer"), new Phrase(25, 10, "Karte", "Gold Saucer"),
        ]);
        Check.Equal(
            "Wörterbuch: Gleiches aus zwei Kategorien",
            string.Join("|", maps.Find("karte", 10).Select(phrase => $"{phrase.Category} {phrase.Key}")), "System 5|Gold Saucer 9");
    }

    private static string Hex(string text) => Convert.ToHexString(Book.Encode(text));

    private static void Encode()
    {
        // Genau so stehen diese Begriffe in den Chatprotokollen des Spiels.
        Check.Equal("Senden: kleine Nummer", Hex(PhraseBook.Mark("Hallo!")), "022E0302CC03");
        Check.Equal("Senden: ab 207 mit Kopf", Hex(PhraseBook.Mark("Bis morgen!")), "022E0402F0D803");
        Check.Equal("Senden: 227", Hex(PhraseBook.Mark("Gut gemacht!")), "022E0402F0E303");
        Check.Equal("Senden: zwei Bytes", Hex(PhraseBook.Mark("Überstrahlung")), "022E0538F23F1803");
        Check.Equal("Senden: Null-Byte ausgelassen", Hex(PhraseBook.Mark("Halle")), "022E0438F10103");
        Check.Equal("Senden: drei Bytes", Hex(PhraseBook.Mark("Bearbeiten")), "022E0639F60186A103");

        var mixed = Book.Encode($"/s Ah, {PhraseBook.Mark("Hallo!")} du");
        Check.Equal("Senden: Text darum bleibt", Encoding.UTF8.GetString(mixed[..7]) + Encoding.UTF8.GetString(mixed[^3..]), "/s Ah,  du");
        Check.Equal("Senden: aus dem Chat kopiert", Hex($"{Open} Hallo! {Close}"), "022E0302CC03");
        Check.Equal("Senden: unbekannt als Text", Encoding.UTF8.GetString(Book.Encode($"{Open}Bonjour{Close}!")), "Bonjour!");
        Check.Equal("Senden: einzelne Klammer fällt weg", Encoding.UTF8.GetString(Book.Encode($"a{Open}b")), "ab");
        Check.Equal("Senden: ohne Begriffe unverändert", Encoding.UTF8.GetString(Book.Encode("Ünï 日本")), "Ünï 日本");

        Check.Equal("Prüfung: ohne Begriff", Book.WithoutPhrases($"a {PhraseBook.Mark("Hallo!")} b"), "a  b");
        Check.Equal("Prüfung: Unbekanntes bleibt", Book.WithoutPhrases($"{Open}Bonjour{Close}"), "Bonjour");

        Check.True("Bestätigung: Begriff mit Leerzeichen", PartEcho.Matches($"Ah {Open} Hallo! {Close} du", $"Ah {PhraseBook.Mark("Hallo!")} du"));
        Check.True("Bestätigung: direkt am Wort", PartEcho.Matches($"Ah{Open} Hallo! {Close}du", $"Ah{PhraseBook.Mark("Hallo!")}du"));
        Check.True("Bestätigung: anderer Begriff", !PartEcho.Matches($"Ah {Open} Halle {Close}", $"Ah {PhraseBook.Mark("Hallo!")}"));
    }

    private static void Splitting()
    {
        // Ein Begriff mit Leerzeichen und Satzende an jeder Stelle rund um die Grenze.
        var phrase = PhraseBook.Mark("Guten Morgen! Wie geht's?");
        foreach (var gap in new[] { " ", string.Empty })
        {
            for (var before = 150; before < 300; before++)
            {
                var text = new string('a', before) + gap + phrase + gap + string.Concat(Enumerable.Repeat("wort ", 80)).TrimEnd();
                var split = MessageSplitter.Split("/em " + text);
                Check.True($"Teilen: Begriff bleibt ganz ({before}, '{gap}')",
                    split.Error is null && split.Parts.Count(part => part.Source.Contains(phrase)) == 1
                    && split.Parts.All(part => part.Source.Count(c => c == Open) == part.Source.Count(c => c == Close)));
            }
        }

        // Lauter Begriffe ohne Leerzeichen dazwischen.
        var many = string.Concat(Enumerable.Repeat(phrase, 40));
        var parts = MessageSplitter.Split(many).Parts;
        Check.Equal("Teilen: nur Begriffe", string.Concat(parts.Select(part => part.Source)), many);
        Check.True("Teilen: jeder Teil beginnt mit einem", parts.All(part => part.Source[0] == Open && part.Source[^1] == Close));
    }

    private static string Repaired(string text)
    {
        var caret = text.IndexOf('|');
        text = text.Remove(caret, 1);
        return PhraseBook.Repair(text, caret) is { } edit ? edit.ApplyTo(text).Insert(edit.CaretAfter, "|") : "nichts";
    }

    private static void Repair()
    {
        Check.Equal("Löschen: Rücktaste hinter dem Begriff", Repaired($"a {Open}Hallo!| b"), "a | b");
        Check.Equal("Löschen: Entf vor dem Begriff", Repaired($"a |Hallo!{Close} b"), "a | b");
        Check.Equal("Löschen: zweiter von zweien", Repaired($"{Open}A{Close}{Open}B|"), $"{Open}A{Close}|");
        Check.Equal("Löschen: erster von zweien", Repaired($"|A{Close}{Open}B{Close}"), $"|{Open}B{Close}");
        Check.Equal("Löschen: ganzer Begriff bleibt", Repaired($"a {Open}Hallo!{Close}| b"), "nichts");
        Check.Equal("Löschen: innen bleibt", Repaired($"a {Open}Hal|lo!{Close} b"), "nichts");
        Check.Equal("Löschen: ohne Begriff", Repaired("a| b"), "nichts");

        // Nach Strg+Z kann anderswo eine halbe Klammer stehen.
        string Cleaned(string text, int caret)
        {
            for (var i = 0; i < 10 && PhraseBook.Repair(text, caret) is { } edit; i++)
            {
                text = edit.ApplyTo(text);

                // Wie ImGui beim Löschen den Cursor mitschiebt.
                caret = caret >= edit.Start + edit.Length ? caret - edit.Length : Math.Min(caret, edit.Start);
            }

            return text;
        }

        Check.Equal("Löschen: schließende Klammer allein", Cleaned($"Wort{Close}{Open}A{Close} b", 5), $"Wort{Open}A{Close} b");
        Check.Equal("Löschen: öffnende Klammer allein", Cleaned($"{Open}A{Close} b {Open}Wort", 2), $"{Open}A{Close} b Wort");
        Check.Equal("Löschen: Begriff im Begriff", Cleaned($"{Open}{Open}A{Close}", 4), $"{Open}A{Close}");
    }

    private static void Help()
    {
        string Names(string prefix) => string.Join("|", Commands.Find(prefix, 10).Select(match => match.Name));
        Check.Equal("Befehle: Anfang", Names("/s"), "/sagen|/sitzen");
        Check.Equal("Befehle: passende Schreibweise", Names("/say"), "/say");
        Check.Equal("Befehle: genauer Treffer zuerst", new CommandList(
            [new CommandEntry(["/abc"], "x"), new CommandEntry(["/lang", "/a"], "y")]).Find("/a", 5)[0].Entry.Description, "y");
        Check.Equal("Befehle: Chatbefehle vor anderen", string.Join("|", new CommandList(
            [new CommandEntry(["/sabotender"], "x"), new CommandEntry(["/say"], "y")]).Find("/sa", 5).Select(match => match.Name)), "/say|/sabotender");
        Check.Equal("Befehle: Plugin", Names("/RPC"), "/rpchat");
        Check.Equal("Befehle: unbekannt", Names("/xyz"), string.Empty);

        var say = Commands.Exact("/SAY")!;
        Check.Equal("Befehle: ein Satz", say.Summary(), "Spricht in der Nähe");
        Check.True("Befehle: Erklärung ohne Namenszeile", say.Details().StartsWith("VERWENDUNG:", StringComparison.Ordinal));
        Check.Equal("Befehle: Erklärung eines Plugins", Commands.Exact("/rpchat")!.Details(), "Öffnet den Chat");
        Check.Equal("Befehle: leere Erklärung", new CommandEntry(["/x"], string.Empty).Summary(), string.Empty);
    }

    internal static InputCompletion Create(bool showCommands = true) => Create(Book, showCommands);

    private static InputCompletion Create(PhraseBook book, bool showCommands = true) => new(
        () => book,
        prefix => [.. Commands.Find(prefix, 10).Select(match => new Suggestion(match.Name, match.Name, match.Entry.Summary(), match.Entry.Details()))],
        name => Commands.Exact(name) is { } entry ? new Suggestion(name, name, entry.Summary(), entry.Details()) : null,
        () => showCommands);

    private sealed class Field(InputCompletion completion, string text)
    {
        public string Text { get; private set; } = text;

        public int Caret { get; set; } = text.Length;

        public InputCompletion Completion => completion;

        public Field Update()
        {
            completion.Update(Text, Caret);
            return this;
        }

        public Field Type(string more)
        {
            Text = Text.Insert(Caret, more);
            Caret += more.Length;
            return Update();
        }

        public Field Tab(int direction = 1) => Apply(completion.Step(Text, Caret, direction));

        public Field Enter()
        {
            completion.Accept();
            return Apply(completion.TakeAccepted(Text));
        }

        public Field Escape()
        {
            completion.Back();
            return Update();
        }

        public Field Down(int times = 1)
        {
            for (var i = 0; i < times; i++)
                completion.Move(1);

            return Update();
        }

        public Field Delete()
        {
            Text = Text.Remove(--Caret, 1);
            return Update();
        }

        public Field Click(int index) => Apply(completion.Pick(Text, index));

        /// <summary>Was in der Liste steht, der gewählte Eintrag in Klammern.</summary>
        public string List => string.Join("|", completion.Items.Select(
            (item, index) => index == completion.Selected ? $"[{item.Label}]" : item.Label));

        public Field Apply(TextEdit? change)
        {
            if (change is { } edit)
            {
                Text = edit.ApplyTo(Text);
                Caret = edit.CaretAfter;
            }

            return Update();
        }
    }

    private static Field Start(string text, bool showCommands = true) => new Field(Create(showCommands), text).Update();

    private static void Tabbing()
    {
        var field = Start("*winkt* hal");
        Check.True("Tab: Begriffe erst auf Tab", field.Completion is { IsOpen: false, ChoosesPhrase: false });
        Check.Equal("Tab: öffnet nur die Liste", field.Tab().Text, "*winkt* hal");
        Check.Equal("Tab: der erste ist gewählt", field.List, "[Hallo!]|Halle");
        Check.True("Tab: Tasten gehören der Liste", field.Completion is { IsOpen: true, ChoosesPhrase: true, ShowsCategories: false });
        Check.Equal("Tab: weiter", field.Tab().List, "Hallo!|[Halle]");
        Check.Equal("Tab: und von vorn", field.Tab().List, "[Hallo!]|Halle");
        Check.Equal("Umschalt+Tab: zurück", field.Tab(-1).List, "Hallo!|[Halle]");

        Check.Equal("Tab: mehrere Wörter", Start("Na, guten mor").Tab().Enter().Text, $"Na, {Open}Guten Morgen!{Close}");
        Check.Equal("Tab: hinter Anführungszeichen", Start("sagt \"hal").Tab().Enter().Text, $"sagt \"{Open}Hallo!{Close}");
        Check.True("Tab: nichts gefunden", !Start("xyz").Tab().Completion.IsOpen);

        var middle = Start("ein hal hier");
        middle.Caret = 7;
        Check.Equal("Tab: mitten im Text", middle.Update().Tab().Enter().Text, $"ein {Open}Hallo!{Close} hier");
        Check.Equal("Tab: Cursor hinter dem Begriff", middle.Caret, 12);

        var nested = Start($"ein {Open}Guten hal{Close}");
        nested.Caret = 14;
        Check.True("Tab: nicht in einem Begriff", !nested.Update().Tab().Completion.IsOpen);
        Check.Equal("Tab: Begriff nach einem Befehl", Start("/say hal").Tab().Enter().Text, $"/say {Open}Hallo!{Close}");
    }

    private static void Choosing()
    {
        var field = Start("hal").Tab();
        Check.Equal("Auswahl: Pfeil runter", field.Down().List, "Hallo!|[Halle]");
        Check.Equal("Auswahl: unten geht es oben weiter", field.Down().List, "[Hallo!]|Halle");
        field.Completion.Move(-1);
        Check.Equal("Auswahl: Pfeil hoch vom ersten zum letzten", field.List, "Hallo!|[Halle]");
        Check.Equal("Auswahl: Enter übernimmt", field.Enter().Text, $"{Open}Halle{Close}");
        Check.True("Auswahl: danach gehört Enter wieder dem Chat", field.Completion is { IsOpen: false, ChoosesPhrase: false, HasAccepted: false });

        Check.Equal("Auswahl: Klick", Start("hal").Tab().Click(1).Text, $"{Open}Halle{Close}");
        Check.Equal("Auswahl: Klick daneben", Start("hal").Tab().Click(-1).Text, "hal");

        var left = Start("hal").Tab().Escape();
        Check.True("Auswahl: Escape schließt", !left.Completion.IsOpen && left.Text == "hal");
        Check.Equal("Auswahl: danach wieder zu öffnen", left.Tab().List, "[Hallo!]|Halle");

        // Ohne Liste bewirken die Tasten nichts.
        var closed = Start("hal");
        closed.Completion.Move(1);
        closed.Completion.Page(1);
        Check.True("Auswahl: ohne Liste nichts zu wählen", closed.Enter().Text == "hal" && !closed.Completion.IsOpen);

        // Zwischen Enter und dem Textfeld kam etwas dazwischen.
        var changed = Start("hal").Tab();
        changed.Completion.Accept();
        Check.True("Auswahl: nur in den Text, zu dem sie gehörte", changed.Completion.TakeAccepted("ganz anders") is null);
        Check.True("Auswahl: und nur einmal", changed.Completion.TakeAccepted("hal") is null);
    }

    private static void Typing()
    {
        var field = Start("*winkt* ha").Tab();
        Check.Equal("Tippen: grenzt ein", field.Type("lle").List, "[Halle]");
        Check.Equal("Tippen: Löschen weitet wieder", field.Delete().Delete().List, "[Hallo!]|Halle");
        Check.Equal("Tippen: Enter ersetzt das ganze Wort", field.Enter().Text, $"*winkt* {Open}Hallo!{Close}");

        // Wer einfach weiterschreibt, soll mit Enter senden und nichts einsetzen.
        Check.True("Tippen: Leerzeichen schließt", !Start("hal").Tab().Type(" ").Completion.IsOpen);
        Check.True("Tippen: ohne Treffer schließt", !Start("hal").Tab().Type("x").Completion.IsOpen);
        Check.True("Tippen: alles gelöscht schließt", !Start("h").Tab().Delete().Completion.IsOpen);

        var moved = Start("ein hal").Tab();
        moved.Caret = 2;
        Check.True("Tippen: Cursor woanders schließt", !moved.Update().Completion.IsOpen);

        // Zeichen und Tab im selben Bild: Die Liste hat das Zeichen noch nicht gesehen.
        var fast = Start("ha").Tab();
        fast.Completion.Step("hallo zusammen", 14, 1);
        Check.True("Tippen: Tab nach fremder Änderung sucht neu", !fast.Completion.IsOpen);
    }

    private static void Browsing()
    {
        var field = Start(string.Empty).Tab();
        Check.Equal("Kategorien: leeres Feld, Reihenfolge des Spiels", field.List, "[Begrüßung]|Orte|Kommandos|Handwerk");
        Check.Equal("Kategorien: mit Anzahl, Doppeltes einmal", string.Join("|", field.Completion.Items.Select(item => item.Summary)), "4|1|2|1");
        Check.True("Kategorien: als solche erkannt", field.Completion.ShowsCategories);

        Check.Equal("Kategorien: Enter öffnet", field.Down(2).Enter().List, "[Überstrahlung]|Halle");
        Check.True("Kategorien: Text bleibt dabei", field is { Text: "", Completion.ShowsCategories: false, Completion.ChoosesPhrase: true });
        Check.Equal("Kategorien: Escape zurück, dieselbe gewählt", field.Escape().List, "Begrüßung|Orte|[Kommandos]|Handwerk");
        Check.Equal("Kategorien: Begriff übernehmen", field.Enter().Down().Enter().Text, $"{Open}Halle{Close}");
        Check.True("Kategorien: zweimal Escape schließt", !Start(string.Empty).Tab().Enter().Escape().Escape().Completion.IsOpen);

        Check.Equal("Kategorien: Klick öffnet", Start(string.Empty).Tab().Click(1).List, "[Limsa Lominsa]");
        Check.Equal("Kategorien: Klick übernimmt", Start("Auf nach ").Tab().Click(1).Click(0).Text, $"Auf nach {Open}Limsa Lominsa{Close}");

        Check.True("Kategorien: hinter einem Leerzeichen", Start("hal ").Tab().Completion.ShowsCategories);
        Check.True("Kategorien: hinter einem Begriff", Start($"{Open}Hallo!{Close}").Tab().Completion.ShowsCategories);
        Check.Equal("Kategorien: hinter einem Sternchen", Start("*").Tab().Enter().Enter().Text, $"*{Open}Guten Morgen!{Close}");
        Check.True("Kategorien: nach einem Befehl", Start("/say ").Tab().Completion.ShowsCategories);

        var typed = Start("Hey ").Tab().Type("h");
        Check.Equal("Kategorien: Tippen sucht überall", typed.List, "[Hallo!]|Halle");
        Check.True("Kategorien: gelöscht zeigt sie wieder", typed.Delete().Completion.ShowsCategories);
        Check.True("Kategorien: Leerzeichen schließt", !typed.Type(" ").Completion.IsOpen);

        var loading = new Field(Create(PhraseBook.Empty), string.Empty).Update();
        Check.True("Kategorien: Wörterbuch noch nicht geladen", !loading.Tab().Completion.IsOpen);
    }

    private static void SameText()
    {
        var book = new PhraseBook(
        [
            new Phrase(17, 1330, "Karte", "System"),
            new Phrase(25, 3010, "Karte", "Gold Saucer"),
        ]);
        string Sent() => Convert.ToHexString(book.Encode(PhraseBook.Mark("Karte")));
        var (map, card) = ("022E0511F2053203", "022E0519F20BC203");

        Check.Equal("Gleicher Text: zuerst der erste", Sent(), map);
        new Field(Create(book), string.Empty).Update().Tab().Down().Enter().Enter();
        Check.Equal("Gleicher Text: der ausgesuchte", Sent(), card);
        new Field(Create(book), "kar").Update().Tab().Enter();
        Check.Equal("Gleicher Text: gesucht wieder der erste", Sent(), map);
    }

    private static void Scrolling()
    {
        var book = new PhraseBook([.. Enumerable.Range(1, 30).Select(i => new Phrase(51, (uint)i, $"Ort {i:00}", "Orte"))]);
        var list = new Field(Create(book), string.Empty).Update().Tab().Enter().Completion;

        void At(string name, int selected, int first) =>
            Check.Equal($"Blättern: {name}", (list.Selected, list.First), (selected, first));

        Check.Equal("Blättern: ganze Kategorie", list.Items.Count, 30);
        for (var i = 0; i < 7; i++)
            list.Move(1);
        At("letzter sichtbarer", 7, 0);
        list.Move(1);
        At("läuft mit", 8, 1);
        list.Move(-1);
        At("zurück ohne Sprung", 7, 1);
        list.Page(1);
        At("Seite weiter", 15, 8);
        list.Page(1);
        list.Page(1);
        At("Seite am Ende", 29, 22);
        list.Move(1);
        At("von unten nach oben", 0, 0);
        list.Move(-1);
        At("von oben nach unten", 29, 22);
        list.Page(-1);
        At("Seite zurück", 21, 21);

        list.Scroll(-100);
        At("Rad nach oben, Auswahl bleibt sichtbar", 7, 0);
        list.Scroll(3);
        At("Rad", 7, 3);
        list.Scroll(100);
        At("Rad bis unten", 22, 22);
    }

    private static void Commanding()
    {
        var command = Start("/s");
        Check.True("Befehl: Liste von selbst", command.Completion is { Items.Count: 2, Selected: -1, Explained: null });
        Check.True("Befehl: Tasten bleiben beim Chat", !command.Completion.ChoosesPhrase);
        Check.Equal("Befehl: Tab", command.Tab().Text, "/sagen");
        Check.True("Befehl: erklärt", command.Completion.Explained?.Label == "/sagen");
        Check.Equal("Befehl: weiter", command.Tab().Text, "/sitzen");
        Check.Equal("Befehl: zurück zum Getippten", command.Tab().Text, "/s");
        Check.Equal("Befehl: Umschalt+Tab", command.Tab(-1).Text, "/sitzen");
        Check.Equal("Befehl: Klick", command.Click(0).Text, "/sagen");
        Check.Equal("Befehl: Klick ohne Tab", Start("/s").Click(1).Text, "/sitzen");
        Check.True("Befehl: einziger Treffer erklärt", Start("/sit").Completion.Explained?.Label == "/sitzen");
        Check.True("Befehl: nach dem Leerzeichen erklärt", Start("/rpchat ").Completion is { Items.Count: 0, Explained.Label: "/rpchat" });
        Check.True("Befehl: beim Schreiben im Kanal still", !Start("/say Hallo").Completion.IsOpen);
        Check.True("Befehl: Klick daneben", Start("/s").Completion.Pick("/s", -1) is null);

        var off = Start("/s", showCommands: false);
        Check.True("Abgeschaltet: nichts von selbst", !off.Completion.IsOpen);
        Check.Equal("Abgeschaltet: Tab geht trotzdem", off.Tab().Text, "/sagen");
        Check.True("Abgeschaltet: keine Erklärung", !Start("/rpchat ", showCommands: false).Completion.IsOpen);

        command.Completion.Close();
        Check.True("Schließen", command.Completion is { IsOpen: false, Selected: -1 });
    }

    private static void LocalCommands()
    {
        var text = string.Concat(Enumerable.Repeat("wort ", 100)).TrimEnd();
        Check.True("Sprache: unbekannt lässt sich nicht teilen", MessageSplitter.Split("/sagen " + text).Error is not null);

        MessageSplitter.LocalNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["/sagen"] = "/say", ["/flüstern"] = "/tell", ["/antworten"] = "/reply", ["/ausdruck"] = "/emote", ["/s"] = "/falsch",
        };
        try
        {
            var split = MessageSplitter.Split("/sagen " + text);
            Check.True("Sprache: /sagen teilt", split.Error is null && split.Parts.Count > 1);
            Check.True("Sprache: Befehl bleibt", split.Parts.All(part => part.Message.StartsWith("/sagen wort", StringComparison.Ordinal)));
            Check.Equal("Sprache: Ziel beim Flüstern", MessageSplitter.Split("/flüstern Aria Wind@Shiva " + text).Command, "/flüstern Aria Wind@Shiva ");
            Check.True("Sprache: Antworten braucht Namen", MessageSplitter.Split("/antworten " + text).Error is not null);
            Check.True("Sprache: Emote", HighlightSegmenter.Input("/ausdruck winkt").IsEmote);
            Check.True("Sprache: Englisches geht vor", MessageSplitter.Canonical("/S") == "/s");
            Check.True("Sprache: Kanal", MessageSplitter.IsChatCommand("/Antworten") && !MessageSplitter.IsChatCommand("/sitzen"));
        }
        finally
        {
            MessageSplitter.LocalNames = new Dictionary<string, string>();
        }
    }
}
