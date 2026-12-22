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

    internal static InputCompletion Create(bool showCommands = true) => new(
        query => [.. Book.Find(query, 10).Select(phrase => new Suggestion(PhraseBook.Mark(phrase.Text), phrase.Text, phrase.Category))],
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
        Check.True("Tab: Begriffe erst auf Tab", !field.Completion.IsOpen);
        Check.Equal("Tab: erster Vorschlag", field.Tab().Text, $"*winkt* {Open}Hallo!{Close}");
        Check.True("Tab: Liste offen", field.Completion is { IsOpen: true, Selected: 0, Items.Count: 2 });
        Check.Equal("Tab: zweiter Vorschlag", field.Tab().Text, $"*winkt* {Open}Halle{Close}");
        Check.Equal("Tab: zurück zum Getippten", field.Tab().Text, "*winkt* hal");
        Check.Equal("Tab: und von vorn", field.Tab().Text, $"*winkt* {Open}Hallo!{Close}");
        Check.Equal("Umschalt+Tab: zum Getippten", field.Tab(-1).Text, "*winkt* hal");
        Check.Equal("Umschalt+Tab: letzter", field.Tab(-1).Text, $"*winkt* {Open}Halle{Close}");
        Check.True("Weitertippen schließt", !field.Type(" ").Completion.IsOpen);
        Check.Equal("Danach neu suchen", field.Type("lim").Tab().Text, $"*winkt* {Open}Halle{Close} {Open}Limsa Lominsa{Close}");
        Check.Equal("Direkt hinter einem Begriff", field.Type("gut").Tab().Text,
            $"*winkt* {Open}Halle{Close} {Open}Limsa Lominsa{Close}{Open}Gut gemacht!{Close}");

        Check.Equal("Tab: mehrere Wörter", Start("Na, guten mor").Tab().Text, $"Na, {Open}Guten Morgen!{Close}");
        Check.Equal("Tab: hinter Anführungszeichen", Start("sagt \"hal").Tab().Text, $"sagt \"{Open}Hallo!{Close}");
        Check.Equal("Tab: nichts gefunden", Start("xyz").Tab().Text, "xyz");
        Check.Equal("Tab: leer", Start(string.Empty).Tab().Text, string.Empty);
        Check.Equal("Tab: hinter Leerzeichen", Start("hal ").Tab().Text, "hal ");

        var middle = Start("ein hal hier");
        middle.Caret = 7;
        Check.Equal("Tab: mitten im Text", middle.Update().Tab().Text, $"ein {Open}Hallo!{Close} hier");
        Check.Equal("Tab: Cursor hinter dem Begriff", middle.Caret, 12);

        var nested = Start($"ein {Open}Guten hal{Close}");
        nested.Caret = 14;
        Check.Equal("Tab: nicht in einem Begriff", nested.Update().Tab().Text, $"ein {Open}Guten hal{Close}");

        var command = Start("/s");
        Check.True("Befehl: Liste von selbst", command.Completion is { Items.Count: 2, Selected: -1, Explained: null });
        Check.Equal("Befehl: Tab", command.Tab().Text, "/sagen");
        Check.True("Befehl: erklärt", command.Completion.Explained?.Label == "/sagen");
        Check.Equal("Befehl: weiter", command.Tab().Text, "/sitzen");
        Check.Equal("Befehl: Klick", command.Apply(command.Completion.Pick(command.Text, 0)).Text, "/sagen");
        Check.Equal("Befehl: Klick ohne Tab", new Func<string>(() =>
        {
            var fresh = Start("/s");
            return fresh.Apply(fresh.Completion.Pick(fresh.Text, 1)).Text;
        })(), "/sitzen");
        Check.True("Befehl: einziger Treffer erklärt", Start("/sit").Completion.Explained?.Label == "/sitzen");
        Check.True("Befehl: nach dem Leerzeichen erklärt", Start("/rpchat ").Completion is { Items.Count: 0, Explained.Label: "/rpchat" });
        Check.True("Befehl: beim Schreiben im Kanal still", !Start("/say Hallo").Completion.IsOpen);
        Check.Equal("Befehl: Begriff im Text", Start("/say hal").Tab().Text, $"/say {Open}Hallo!{Close}");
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
