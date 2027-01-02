using System.Reflection;
using Dalamud.Plugin.Services;
using Newtonsoft.Json.Linq;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Tests;

/// <summary>Der Legasthenie-Modus: Wörterbuch, falsche Wörter finden, Vorschläge und der Weg über Tab.</summary>
public static class SpellingTests
{
    private static readonly string[] Names = ["Kira", "Falkenau"];

    private static GermanWords words = null!;

    public static void Run()
    {
        var before = L.Current;
        L.Current = UiLanguage.German;
        words = new GermanWords(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "words", "deutsch.bin")));

        Dictionary();
        Broken();
        NormalText();
        Mistakes();
        Skipped();
        Suggestions();
        EverySuggestionIsRight();
        Learning();
        LearningWithApostrophe();
        Correcting();
        CorrectingWithPhrases();
        Clicking();
        Switches();
        L.Current = before;
    }

    private static SpellChecker Checker(Action<string>? learn = null) =>
        new(words, word => Names.Contains(word, StringComparer.OrdinalIgnoreCase), learn);

    private static string Found(string text) =>
        string.Join("|", Checker().Check(text).Select(word => text.Substring(word.Start, word.Length)));

    private static void Dictionary()
    {
        Check.True("Wörterbuch: groß genug", words.Count > 600_000);
        Check.True("Wörterbuch: Hund", words.Contains("Hund"));
        Check.True("Wörterbuch: hund klein nicht", !words.Contains("hund"));
        Check.True("Wörterbuch: Anfang eines Wortes nicht", !words.Contains("Abenteu"));
        Check.True("Wörterbuch: Wort mit Anhang nicht", !words.Contains("Abenteurerxy"));
        Check.True("Wörterbuch: leer", !words.Contains(string.Empty));
        Check.True("Wörterbuch: Umlaut und ß", words.Contains("lächelt") && words.Contains("draußen"));
        Check.True("Wörterbuch: häufig vor selten", words.Frequency("nicht") > words.Frequency("Taverne"));
        Check.Equal("Wörterbuch: fehlt", words.Frequency("qxyz"), -1);
        Check.True("Wörterbuch: aus dem Spiel", words.Contains("Chocobo") && words.Contains("Ul'dah") && words.Contains("Miqo'te"));
    }

    private static void Broken()
    {
        var whole = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "words", "deutsch.bin"));
        foreach (var (name, data) in new (string, byte[])[]
                 {
                     ("leer", []), ("fremd", [1, 2, 3, 4, 5, 6, 7, 8]), ("nur der Anfang", whole[..200]),
                     ("halb", whole[..(whole.Length / 2)]), ("ohne die Häufigkeiten", whole[..^600_000]),
                 })
        {
            try
            {
                _ = new GermanWords(data);
                Check.True($"Wörterbuch {name}: abgelehnt", false);
            }
            catch (InvalidDataException)
            {
                Check.True($"Wörterbuch {name}: abgelehnt", true);
            }
        }
    }

    /// <summary>In richtig Geschriebenem darf nichts unterstrichen sein: Ein falscher Alarm verunsichert.</summary>
    private static void NormalText()
    {
        string[] texts =
        [
            "Kaum hatte sich die schwere Tavernentür hinter ihr geschlossen, schüttelte sie den Regen aus ihrem dunklen Haar.",
            "\"Guten Abend\", sagte sie leise und schob sich auf einen der wackeligen Barhocker. *lächelt dem Wirt müde zu*",
            "Ihre spitzen Ohren zuckten, als draußen ein Chocobo krächzte und die Fensterläden im Sturmwind klapperten.",
            "Die Miqo'te schnurrt zufrieden und rollt sich vor dem Kaminfeuer zusammen.",
            "Hey, wollen wir nachher noch ne Runde Dungeons machen? Bin grad noch am Crafter leveln, brauch noch so ca. 20 Min.",
            "jaaaa gern, sag einfach Bescheid wenn du soweit bist :D hab eh nix vor heut Abend",
            "Ich glaub der Tank hat kurz dc, wartet mal kurz bitte.",
            "\"D-das war ich nicht!\", stammelt er und weicht einen Schritt zurück. \"Ehrenwort!\"",
            "Zwischen den moosbedeckten Ruinen steigt Nebel auf. Irgendwo ruft ein Käuzchen.",
            "ooc: bin gleich wieder da, muss kurz den Hund rauslassen, 5 min",
            "Wer hat denn Lust auf nen Kneipenabend im Lavendelbeete? Ab 20 Uhr geht's los!",
            "Sie wirft ihm einen vielsagenden Seitenblick zu und lehnt sich gegen die efeubewachsene Steinmauer.",
            "Ehrfürchtig kniet der Novize vor dem Altar nieder und lauscht dem Chorgesang der Priesterinnen.",
            "\"Verflixt und zugenäht!\", flucht er, als ihm der Trank aus den Fingern gleitet und auf den Fliesen zerspringt.",
            "Könnt ihr bitte kurz warten? Ich muss noch schnell mein Zeug reparieren und umloggen, geht ganz fix.",
            "ICH HAB GESAGT RUHE! Kira Falkenau, Kiras Schwester und Kira's Bruder kommen auch.",
            "Das Schöne daran ist das Warten. Trennlinie, Flüstergespräch, Arbeitszimmer, zusammenzubleiben, rauszukommen.",
            "Gib mir mal 2k Gil, treffen um 20h bei X13 Y8 im lvl50er Gebiet.",
            "*tritt achselzuckend und stirnrunzelnd näher, nickt augenzwinkernd und dreht sich schwanzwedelnd um*",
            "Schulterzuckend sieht er sie an. Tränenüberströmt und blutbefleckt steht sie im windzerzausten Gras.",
            "Ihre Schwanzspitze zuckt, die Hand liegt am Schwertknauf, die Augen sind eisblau und die Wangen zornesrot.",
        ];
        foreach (var text in texts)
            Check.Equal($"Richtig: {text[..30]}", Found(text), string.Empty);
    }

    private static void Mistakes()
    {
        Check.Equal("Falsch: eins", Found("Das ist fileicht gut."), "fileicht");
        Check.Equal("Falsch: mehrere", Found("Der Fogel sizt auf dem Baum und sinkt ein Liet."), "Fogel|sizt|Liet");
        Check.Equal("Falsch: Hauptwort klein", Found("Ich habe einen hund und eine katze."), "hund|katze");
        Check.Equal("Falsch: am Satzanfang", Found("Fileicht morgen."), "Fileicht");
        Check.Equal("Falsch: alte Schreibung", Found("Ich muß, weil daß so ist."), "muß|daß");
        Check.Equal("Falsch: steht im Duden, ist es aber nie", Found("Ich weis, ich muste gehen, er hatt Hunger."), "weis|muste|hatt");
        Check.Equal("Falsch: Wirt bleibt richtig", Found("Der Wirt wirt müde, der Freund auch."), "wirt");
        Check.Equal("Falsch: zusammen statt getrennt", Found("Ich will garnicht, aufjedenfall, zuende."), "garnicht|aufjedenfall|zuende");
        Check.Equal("Falsch: in Sternchen und Anführungszeichen", Found("*lechelt* \"Halo Wellt\""), "lechelt|Wellt");
        Check.Equal("Falsch: nach dem Bindestrich", Found("Tavernen-Apend"), "Apend");
        Check.Equal("Falsch: gemischt", Found("HuNd"), "HuNd");
        Check.Equal("Falsch: verschriebene Partizipien", Found("achselzukend stirnrunselnd trehnenüberströmt"), "achselzukend|stirnrunselnd|trehnenüberströmt");

        var word = Checker().Check("Na, fileicht?").Single();
        Check.True("Falsch: Stelle", word is { Start: 4, Length: 8, End: 12 });
    }

    private static void Skipped()
    {
        Check.Equal("Übergangen: Befehl", Found("/sitt fileicht"), string.Empty);
        Check.Equal("Übergangen: nur der Befehl davor", Found("/em lechelt"), "lechelt");
        Check.Equal("Übergangen: Name beim Flüstern", Found("/tell Wxyz Qrstu@Phoenix fileicht"), "fileicht");
        Check.Equal("Übergangen: Name noch nicht fertig", Found("/tell Wxyz Qrst"), string.Empty);
        Check.Equal("Übergangen: nur das Ziel, nicht das Wort danach", Found("/tell <t> fileicht gud"), "fileicht|gud");
        Check.Equal("Übergangen: Ziel ohne Text", Found("/tell <t>"), string.Empty);
        Check.Equal("Übergangen: Ziel mit mehreren Leerzeichen", Found("/tell  Wxyz  Qrstu@Phoenix fileicht"), "fileicht");
        Check.Equal("Übergangen: Antwort hat kein Ziel", Found("/r fileicht gud"), "fileicht|gud");
        Check.Equal("Übergangen: Adresse", Found("Schaut auf https://ffxiv-rollnspil.carrd.co/seitn vorbei"), string.Empty);
        Check.Equal("Übergangen: Platzhalter", Found("Hallo <tt> <wait.3> <se.1>"), string.Empty);
        Check.Equal("Übergangen: übersetzter Begriff", Found($"{PhraseBook.Mark("Heyy Mornin")} fileicht"), "fileicht");
        Check.Equal("Übergangen: andere Schrift", Found("こんにちは Привет"), string.Empty);
        Check.Equal("Übergangen: gezogen", Found("neeeein hahahaaa soooo"), string.Empty);
        Check.Equal("Übergangen: leer", Found(string.Empty), string.Empty);
    }

    /// <summary>Typische Fehler bei Legasthenie: nach Gehör, gespiegelt, verdreht, verdoppelt, ausgelassen.</summary>
    private static void Suggestions()
    {
        foreach (var pair in new[]
                 {
                     "fileicht=vielleicht", "Fahrad=Fahrrad", "Kese=Käse", "ferstehen=verstehen", "Schbil=Spiel", "nehmlich=nämlich",
                     "zimlich=ziemlich", "hir=hier", "wier=wir", "komen=kommen", "solte=sollte", "müsen=müssen", "höhren=hören",
                     "Stul=Stuhl", "Tühr=Tür", "Fenzter=Fenster", "hunt=Hund", "Katse=Katze", "strase=Straße", "heist=heißt",
                     "sakte=sagte", "lechelt=lächelt", "schmunselt=schmunzelt", "richtich=richtig", "ruich=ruhig", "balt=bald",
                     "dald=bald", "adend=Abend", "heude=heute", "Foier=Feuer", "Schwerd=Schwert", "Kemfer=Kämpfer", "Magir=Magier",
                     "Tafane=Taverne", "Abendteuer=Abenteuer", "Vata=Vater", "Schwesta=Schwester", "irgentwie=irgendwie",
                     "eigendlich=eigentlich", "warscheinlich=wahrscheinlich", "Überaschung=Überraschung", "Rythmus=Rhythmus",
                     "interresant=interessant", "Kwatsch=Quatsch", "Fogel=Vogel", "Hekse=Hexe", "Fuks=Fuchs", "Gebutstag=Geburtstag",
                     "Könik=König", "glüklich=glücklich", "plözlich=plötzlich", "schleslich=schließlich", "bischen=bisschen",
                     "gefehrlich=gefährlich", "Froindin=Freundin", "schreipt=schreibt", "ferloren=verloren", "Chokobo=Chocobo",
                     "garnicht=gar nicht", "zuende=zu Ende", "ausversehen=aus Versehen", "weis=weiß", "vorraus=voraus",
                     "Tavernentühr=Tavernentür", "ulda=Ul'dah",
                 })
        {
            var (wrong, right) = (pair.Split('=')[0], pair.Split('=')[1]);
            var found = Checker().Suggest(wrong, 5);
            Check.True($"Vorschlag {wrong}: {right} unter {string.Join(", ", found)}", found.Take(wrong == "ulda" ? 5 : 2).Contains(right));
        }

        Check.Equal("Vorschlag: Hauptwort klein geschrieben", Checker().Suggest("tavernentür", 5)[0], "Tavernentür");
        Check.True("Vorschlag: Eigenschaftswort bleibt klein", !Checker().Suggest("augenzwinkernd", 5).Contains("Augenzwinkernd"));
        Check.Equal("Vorschlag: am Satzanfang groß", Checker().Suggest("Garnicht", 5)[0], "Gar nicht");
        Check.Equal("Vorschlag: Name klein geschrieben", Checker().Suggest("kira", 5)[0], "Kira");
        Check.Equal("Vorschlag: Anhang bleibt", Checker().Suggest("geet's", 5)[0], "geht's");
        Check.Equal("Vorschlag: höchstens so viele", Checker().Suggest("hunt", 3).Count, 3);
        Check.Equal("Vorschlag: für Unsinn nichts", Checker().Suggest("qxyzqxyzqxyzqxyz", 5).Count, 0);
        Check.True("Vorschlag: kein Schimpfwort", !Checker().Suggest("Fozte", 10).Contains("Fotze"));
        _ = Checker().Suggest(new string('a', 5000), 5);
        _ = Checker().Suggest("ab", 5);
    }

    /// <summary>Was vorgeschlagen wird, darf danach nicht gleich wieder unterstrichen sein.</summary>
    private static void EverySuggestionIsRight()
    {
        var checker = Checker();
        var random = new Random(7);
        string[] base_ = ["vielleicht", "Abenteurer", "lächelt", "Schwertkämpfer", "draußen", "Rüstung", "flüstert", "Zauberer", "Mitternacht"];
        for (var i = 0; i < 400; i++)
        {
            var letters = base_[i % base_.Length].ToList();
            for (var change = 0; change < 1 + i % 2; change++)
            {
                var at = random.Next(letters.Count);
                switch (random.Next(3))
                {
                    case 0: letters.RemoveAt(at); break;
                    case 1: letters.Insert(at, "abdefgiklmnoprstuwz"[random.Next(19)]); break;
                    default: letters[at] = "abdefgiklmnoprstuwz"[random.Next(19)]; break;
                }
            }

            var wrong = new string([.. letters]);
            var bad = checker.Suggest(wrong, 5).Where(right => checker.Check(right).Count > 0).ToList();
            Check.Equal($"Vorschläge zu {wrong} sind richtig", string.Join(", ", bad), string.Empty);
        }
    }

    private static void Learning()
    {
        var learned = new HashSet<string>();
        var checker = new SpellChecker(words, learned.Contains, word => learned.Add(word));
        Check.Equal("Merken: vorher falsch", checker.Check("Krötengrumm").Count, 1);
        var version = checker.Version;
        checker.Learn("Krötengrumm");
        Check.Equal("Merken: danach richtig", checker.Check("Krötengrumm").Count, 0);
        Check.True("Merken: alte Ergebnisse gelten nicht mehr", checker.Version != version);
    }

    /// <summary>Im Text steht womöglich ein geschwungener Apostroph, in der Liste ein gerader, oder umgekehrt.</summary>
    private static void LearningWithApostrophe()
    {
        var configuration = new Configuration { DyslexiaMode = true, SpellingHelp = true };
        var saved = 0;
        var spelling = new Spelling(
            configuration, () => saved++, Path.Combine(AppContext.BaseDirectory, "words", "deutsch.bin"),
            () => PhraseBook.Empty, () => null, DispatchProxy.Create<IPluginLog, Silent>());
        SpinWait.SpinUntil(() => spelling.Checker is not null, TimeSpan.FromSeconds(20));

        Check.Equal("Apostroph: vorher falsch", spelling.Checker!.Check("Krumbolt’s Krumbolt's").Count, 2);
        spelling.Checker.Learn("Krumbolt’s");
        Check.Equal("Apostroph: gemerkt wie geschrieben", configuration.OwnWords, "Krumbolt’s");
        Check.Equal("Apostroph: danach beide richtig", spelling.Checker!.Check("Krumbolt’s Krumbolt's").Count, 0);
        Check.Equal("Apostroph: gespeichert", saved, 1);

        configuration.OwnWords = "D'Artagnax";
        Check.Equal("Apostroph: gerade eingetragen", spelling.Checker!.Check("D’Artagnax D'Artagnax").Count, 0);
        Check.Equal("Apostroph: nicht mehr in der Liste", spelling.Checker!.Check("Krumbolt’s").Count, 1);
    }

    public class Silent : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? arguments) => null;
    }

    private static InputCompletion Completion(SpellChecker? checker, PhraseBook? book = null) =>
        new(() => book ?? PhraseBook.Empty, _ => [], _ => null, () => true, () => checker);

    private static string Labels(InputCompletion completion) => string.Join("|", completion.Items.Select(item => item.Label));

    private static void Correcting()
    {
        const string text = "Das ist fileicht gut";
        var completion = Completion(Checker());
        completion.Update(text, 16);
        Check.Equal("Tab: ändert noch nichts", completion.Step(text, 16, 1), null);
        Check.True("Tab: Verbesserung zuerst", completion.Items[0].Label == "vielleicht" && completion.Selected == 0);
        Check.Equal("Tab: merken steht dahinter", completion.Items[^1].Learn, "fileicht");
        completion.Accept();
        var edit = completion.TakeAccepted(text)!.Value;
        Check.Equal("Enter: verbessert", edit.ApplyTo(text), "Das ist vielleicht gut");
        Check.Equal("Enter: Cursor dahinter", edit.CaretAfter, 18);
        Check.True("Enter: Liste zu", !completion.IsOpen);

        completion.Step(text, 11, 1);
        Check.Equal("Mitten im Wort: ganzes Wort ersetzt", completion.Pick(text, 0)!.Value.ApplyTo(text), "Das ist vielleicht gut");

        const string finished = "Das ist fileicht, ";
        completion.Step(finished, finished.Length, 1);
        edit = completion.Pick(finished, 0)!.Value;
        Check.Equal("Nach dem Leerzeichen: geht noch", edit.ApplyTo(finished), "Das ist vielleicht, ");
        Check.Equal("Nach dem Leerzeichen: Cursor bleibt am Ende", edit.CaretAfter, "Das ist vielleicht, ".Length);

        completion.Step(text, 7, 1);
        Check.True("Richtiges Wort: keine Liste", !completion.IsOpen);
        completion.Step(text, 20, 1);
        Check.True("Anderes Wort: keine Liste", !completion.IsOpen);

        completion.Step(text, 16, 1);
        completion.Update(text + "!", 21);
        Check.True("Weitergeschrieben: Liste zu", !completion.IsOpen);

        // Ohne Vorschlag ist nichts gewählt, und Enter merkt sich nicht aus Versehen Unsinn.
        string? learned = null;
        completion = Completion(Checker(word => learned = word));
        completion.Step("qxyzqxyzqxyz", 12, 1);
        Check.True("Kein Vorschlag: nichts gewählt", completion.Items.Count == 1 && completion.Selected == -1);
        completion.Accept();
        Check.True("Kein Vorschlag: Enter schließt nur", learned is null && !completion.IsOpen && !completion.HasAccepted);
        completion.Step("qxyzqxyzqxyz", 12, 1);
        completion.Move(-1);
        Check.Equal("Kein Vorschlag: Pfeil wählt", completion.Selected, 0);
        completion.Accept();
        Check.True("Merken: über die Liste", learned == "qxyzqxyzqxyz" && !completion.IsOpen);

        completion = Completion(null);
        completion.Step(text, 16, 1);
        Check.True("Ausgeschaltet: keine Liste", !completion.IsOpen);
    }

    private static void CorrectingWithPhrases()
    {
        var book = new PhraseBook([new Phrase(2, 203, "Hallo!", "Begrüßung"), new Phrase(51, 1, "Halatali", "Orte")]);
        var completion = Completion(Checker(), book);
        completion.Step("hal", 3, 1);
        Check.True("Mit Begriffen: erst verbessern", completion.Items[0].Correction is not null);
        Check.True("Mit Begriffen: danach die Begriffe", Labels(completion).EndsWith("|Hallo!|Halatali", StringComparison.Ordinal));
        var phrase = completion.Items.Count - 2;
        Check.Equal("Mit Begriffen: Begriff geht noch", completion.Pick("hal", phrase)!.Value.ApplyTo("hal"), PhraseBook.Mark("Hallo!"));

        completion.Step("hal", 3, 1);
        completion.Update("hall", 4);
        Check.Equal("Mit Begriffen: Weitertippen grenzt ein", Labels(completion), "Hallo!");

        completion.Step("Hallo ", 6, 1);
        Check.True("Richtig geschrieben: Kategorien wie im Spiel", completion.ShowsCategories);
        completion.Close();
        completion.Step("Halo fileicht ", 14, 1);
        Check.True("Falsch geschrieben: Vorschläge statt Kategorien", !completion.ShowsCategories && completion.Items[0].Label == "vielleicht");
    }

    private static void Clicking()
    {
        const string text = "fileicht morgen";
        var completion = Completion(Checker());
        completion.RequestAt(new UnknownWord(0, 8));
        Check.True("Rechtsklick: gemerkt", completion.HasRequest);
        Check.Equal("Rechtsklick: Cursor hinter das Wort", completion.TakeRequest(), 8);
        Check.True("Rechtsklick: nur einmal", !completion.HasRequest && completion.TakeRequest() is null);
        completion.Step(text, 8, 1);
        Check.Equal("Rechtsklick: Vorschläge", completion.Items[0].Label, "vielleicht");
        completion.RequestAt(new UnknownWord(0, 8));
        completion.Close();
        Check.True("Rechtsklick: verfällt mit der Liste", !completion.HasRequest);
    }

    private static void Switches()
    {
        var configuration = new Configuration { Font = ChatFont.Gelasio };
        Check.True("Modus: anfangs aus", !configuration.DyslexiaMode && !configuration.ChecksSpelling());
        Check.True("Modus aus: nicht leichter lesen", !configuration.ReadsEasily());

        configuration.DyslexiaMode = true;
        Check.True("Modus an: Rechtschreibhilfe", configuration.ChecksSpelling());
        Check.True("Modus an: leichter lesen", configuration.ReadsEasily());
        Check.Equal("Modus an: eigene Schrift bleibt", configuration.ChosenFont(), ChatFont.Gelasio);

        foreach (var language in new[] { UiLanguage.English, UiLanguage.French, UiLanguage.Japanese })
        {
            L.Current = language;
            Check.True($"Modus in {language}: ruht", !configuration.UsesDyslexiaMode() && !configuration.ChecksSpelling());
            Check.True($"Modus in {language}: nicht leichter lesen", !configuration.ReadsEasily());
        }

        L.Current = UiLanguage.German;
        Check.True("Modus: zurück auf Deutsch wieder an", configuration.ChecksSpelling());
        configuration.SpellingHelp = false;
        Check.True("Nur lesen", !configuration.ChecksSpelling() && configuration.ReadsEasily());
        configuration.SpellingHelp = true;
        configuration.EasyReading = false;
        Check.True("Nur schreiben", configuration.ChecksSpelling() && !configuration.ReadsEasily());
        Check.Equal("OpenDyslexic ist wählbar", new Configuration { Font = ChatFont.OpenDyslexic }.ChosenFont(), ChatFont.OpenDyslexic);

        // Nach 0.5.30.0: Wer den Modus schon an hatte, behält OpenDyslexic.
        Configuration Old(bool mode, bool easy, int version = 6)
        {
            var old = new Configuration { Version = version, Font = ChatFont.Gelasio, DyslexiaMode = mode, EasyReading = easy };
            old.Characters.Add(new CharacterSettings { ContentId = 1, Name = "Bo", Settings = new JObject { ["Font"] = 4, ["Version"] = 6 } });
            old.KeepFontOfDyslexiaMode();
            old.EnsureTabs();
            return old;
        }

        var kept = Old(true, true);
        Check.True("Update mit Modus: OpenDyslexic bleibt", kept.ChosenFont() == ChatFont.OpenDyslexic && kept.Version == 7);
        new CharacterSettingsStore(kept).LogIn(1, "Bo", "Odin");
        Check.Equal("Update mit Modus: auch beim anderen Charakter", kept.ChosenFont(), ChatFont.OpenDyslexic);
        foreach (var (mode, easy, version) in new[] { (false, true, 6), (true, false, 6), (true, true, 7) })
        {
            var same = Old(mode, easy, version);
            Check.Equal($"Update {mode}, {easy}, {version}: eigene Schrift bleibt", same.ChosenFont(), ChatFont.Gelasio);

            // Erst danach eingeschaltet, dann der andere Charakter: Er behält seine.
            same.DyslexiaMode = same.EasyReading = true;
            new CharacterSettingsStore(same).LogIn(1, "Bo", "Odin");
            same.EnsureTabs();
            Check.Equal($"Update {mode}, {easy}, {version}: auch beim anderen", same.ChosenFont(), ChatFont.OpenSans);
        }
    }
}
