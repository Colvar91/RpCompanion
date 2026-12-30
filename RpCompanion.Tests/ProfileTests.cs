using System.IO.Compression;
using System.Reflection;
using System.Text;
using Dalamud.Game.Text;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using Newtonsoft.Json.Linq;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;
using RpCompanion.Windows;

namespace RpCompanion.Tests;

/// <summary>RP-Profile: Code zum Weitergeben, Verzeichnis, Datei, Textfeld und Namen im Chat.</summary>
public static class ProfileTests
{
    private const ulong Aria = 18_014_398_509_481_985;
    private const ulong Bo = 18_014_398_509_481_986;

    private static readonly DateOnly Day = new(2026, 12, 30);

    public static void Run()
    {
        CodeRoundTrip();
        CodeInOtherText();
        BrokenCodes();
        HostileCodes();
        ForeignText();
        Limits();
        OwnProfiles();
        Directory();
        BookOnDisk();
        Store();
        Wrapping();
        EditingWrapped();
        RandomEdits();
        NamesInChat();
        Looks();
        Texts();
    }

    private static CharacterProfile Full()
    {
        var profile = new CharacterProfile
        {
            Name = "Aria \"Sturm\" Wind",
            Title = "Hüterin der 風の *Klinge*",
            Color = 0x6FC8F0,
            Status = RoleplayStatus.OpenForContact,
            Currently = "Sitzt am Tresen.\n\nWartet.",
            OutOfCharacter = "Deutsch / English",
        };
        profile.Glances.Add(new ProfileGlance { Icon = (int)FontAwesomeIcon.Star, Title = "Narbe", Text = "Quer über die Wange." });
        profile.Glances.Add(new ProfileGlance { Icon = (int)FontAwesomeIcon.Star, Title = "", Text = "Riecht nach Regen." });
        foreach (var field in Enum.GetValues<ProfileField>())
            profile.Fields[field] = $"{field} ä";
        foreach (var section in Enum.GetValues<ProfileSection>())
            profile.Sections[section] = $"Erster Absatz: {section}.\n\nZweiter.";
        foreach (var trait in Enum.GetValues<ProfileTrait>())
            profile.Traits[trait] = (int)trait % 2 == 0 ? 5 : -3;

        return profile;
    }

    private static string Json(CharacterProfile profile) => ProfileJson.Write(profile).ToString();

    private static string CodeOf(CharacterProfile profile) =>
        ProfileCode.Write(new SharedProfile("Aria Wind", "Shiva", Day, profile));

    /// <summary>Ein Code mit beliebigem Inhalt, wie ihn jemand von Hand bauen könnte.</summary>
    private static string Pack(byte[] content, int version = 1)
    {
        using var packed = new MemoryStream();
        using (var brotli = new BrotliStream(packed, CompressionLevel.Fastest, leaveOpen: true))
            brotli.Write(content);

        return $"RPC{version}-{Convert.ToBase64String(packed.ToArray()).TrimEnd('=')}.";
    }

    private static string Pack(string json) => Pack(Encoding.UTF8.GetBytes(json));

    private static void CodeRoundTrip()
    {
        var profile = Full();
        var (read, problem) = ProfileCode.Read(CodeOf(profile));
        Check.Equal("Profilcode: lesbar", problem, ProfileCodeProblem.None);
        Check.Equal("Profilcode: Besitzer", (read?.Name, read?.World, read?.Date), ("Aria Wind", "Shiva", Day));
        Check.Equal("Profilcode: alles kommt an", Json(read!.Profile), Json(profile));
        Check.Equal("Profil: Kopie ist gleich", Json(profile.Copy()), Json(profile));

        var copy = profile.Copy();
        copy.Fields[ProfileField.Age] = "99";
        copy.Glances[0].Title = "anders";
        Check.True("Profil: Kopie hängt nicht am Original", profile.Field(ProfileField.Age) != "99" && profile.Glances[0].Title == "Narbe");

        // Discord schneidet normale Nachrichten bei 2000 Zeichen ab.
        Check.True("Profilcode: ein übliches Profil passt in eine Nachricht", CodeOf(profile).Length < 1500);

        // Jede Länge, damit das Auffüllen von Base64 stimmt.
        for (var length = 1; length <= 60; length++)
        {
            var name = new string('n', length);
            Check.Equal(
                $"Profilcode: Name mit {length} Zeichen",
                ProfileCode.Read(CodeOf(new CharacterProfile { Name = name })).Profile?.Profile.Name, name);
        }
    }

    private static void CodeInOtherText()
    {
        var code = CodeOf(Full());
        var broken = string.Concat(code.Select((letter, i) => i % 60 == 59 ? $"{letter}\r\n" : letter.ToString()));
        string[] texts =
        [
            $"  {code}\n", $"Hier mein Profil: {code} Viel Spaß.", $"```{code}```", broken, code.Replace("A", "A\u200B"),
        ];
        foreach (var text in texts)
            Check.Equal("Profilcode: in anderem Text", ProfileCode.Read(text).Profile?.Name, "Aria Wind");
    }

    private static void BrokenCodes()
    {
        var code = CodeOf(Full());
        foreach (var text in new[] { "", "Hallo", "RPC-", "RPC1", "https://example.com" })
            Check.Equal($"Profilcode: keiner in \"{text}\"", ProfileCode.Read(text), (null, ProfileCodeProblem.Missing));

        Check.Equal("Profilcode: Ende fehlt", ProfileCode.Read(code[..^1]).Problem, ProfileCodeProblem.Incomplete);
        Check.Equal("Profilcode: Hälfte fehlt", ProfileCode.Read(code[..(code.Length / 2)]).Problem, ProfileCodeProblem.Incomplete);
        Check.Equal("Profilcode: neuere Version", ProfileCode.Read(code.Replace("RPC1-", "RPC2-")).Problem, ProfileCodeProblem.TooNew);
        Check.Equal("Profilcode: leer", ProfileCode.Read("RPC1-.").Problem, ProfileCodeProblem.Damaged);
        Check.Equal("Profilcode: keine Base64-Zeichen", ProfileCode.Read("RPC1-äöü!.").Problem, ProfileCodeProblem.Damaged);

        // Irgendein vertauschtes Zeichen darf nie zum Absturz führen.
        var random = new Random(5);
        for (var i = 0; i < 3000; i++)
        {
            var letters = code.ToCharArray();
            for (var change = 0; change <= i % 4; change++)
                letters[random.Next(5, letters.Length - 1)] = (char)random.Next(33, 127);

            var (profile, problem) = ProfileCode.Read(new string(letters));
            Check.True("Profilcode: beschädigt", (profile is null) == (problem != ProfileCodeProblem.None));
        }
    }

    private static void HostileCodes()
    {
        // Wenige Bytes, die sich zu 50 MB entpacken.
        Check.Equal("Profilcode: Bombe", ProfileCode.Read(Pack(new byte[50_000_000])).Problem, ProfileCodeProblem.Damaged);
        Check.Equal(
            "Profilcode: endlos lang", ProfileCode.Read("RPC1-" + new string('A', 5_000_000) + ".").Problem, ProfileCodeProblem.Damaged);
        Check.Equal(
            "Profilcode: tief verschachtelt",
            ProfileCode.Read(Pack(string.Concat(Enumerable.Repeat("{\"a\":", 5000)))).Problem, ProfileCodeProblem.Damaged);
        foreach (var json in new[] { "", "[]", "null", "5", "{}", "{\"owner\":\"A B\"}", "{\"owner\":\"A B\",\"world\":\"W\",\"profile\":[]}", "{\"owner\":5,\"world\":\"W\",\"profile\":{}}" })
            Check.Equal($"Profilcode: Inhalt {json}", ProfileCode.Read(Pack(json)).Problem, ProfileCodeProblem.Damaged);

        // Falsche Arten und unbekannte Namen fallen weg, der Rest bleibt lesbar.
        const string odd = """
            {"owner":"A B","world":"W","date":"irgendwann","profile":{
              "name":["x"],"title":"Titel","color":-5,"status":"2","currently":7,
              "fields":{"Age":"30","Shoe":"44","1":"Zahl","Race":{"a":1}},
              "traits":{"Order":99,"Caution":-99,"Reason":0,"Courage":"3","Honesty":99999999999999999999,"New":2},
              "sections":"kein Objekt","glances":[1,{"icon":999999,"title":"a"},{"icon":"x","text":"b"},{},{"title":"c"},{"title":"d"},{"title":"e"},{"title":"f"}]}}
            """;
        var (shared, problem) = ProfileCode.Read(Pack(odd));
        var profile = shared?.Profile;
        Check.Equal("Profilcode: Seltsames ist lesbar", problem, ProfileCodeProblem.None);
        Check.Equal("Profilcode: Datum unbekannt", shared?.Date, default(DateOnly));
        Check.Equal("Profilcode: nur Gültiges", (profile?.Name, profile?.Title, profile?.Color, profile?.Status), ("", "Titel", null, RoleplayStatus.None));
        Check.Equal("Profilcode: nur bekannte Angaben", string.Join(",", profile!.Fields.Select(f => $"{f.Key}={f.Value}")), "Age=30");
        Check.Equal("Profilcode: Wesenszüge begrenzt", string.Join(",", profile.Traits.Select(t => $"{t.Key}={t.Value}")), "Order=5,Caution=-5");
        Check.Equal("Profilcode: höchstens fünf Einträge", string.Concat(profile.Glances.Select(g => g.Title + g.Text)), "abcde");
        Check.True("Profilcode: nur mitgelieferte Symbole", profile.Glances.All(g => ProfileIcons.All.Contains((FontAwesomeIcon)g.Icon)));
    }

    private static void ForeignText()
    {
        Check.Equal("Fremder Text: Steuerzeichen", CharacterProfile.Clean("a\tb\0c\nd", 100), "a b c d");
        Check.Equal("Fremder Text: Absätze", CharacterProfile.Clean("a\r\nb\rc\n", 100, multiline: true), "a\nb\nc");
        Check.Equal("Fremder Text: Schreibrichtung", CharacterProfile.Clean("\u202Eevil\u2066 \u200Bok", 100), "evil ok");
        Check.Equal("Fremder Text: nur Unsichtbares", CharacterProfile.Clean("\u200B\u202E", 100), "");
    }

    private static void Limits()
    {
        Check.Equal("Kürzen: passt", CharacterProfile.Clip("äöü", 6), "äöü");
        Check.Equal("Kürzen: kein halbes Zeichen", CharacterProfile.Clip("äöü", 5), "äö");
        Check.Equal("Kürzen: kein halbes Emoji", CharacterProfile.Clip("a😀b", 4), "a");
        Check.Equal("Kürzen: Emoji ganz", CharacterProfile.Clip("a😀b", 5), "a😀");

        var profile = new CharacterProfile { Name = new string('漢', 500) };
        foreach (var section in Enum.GetValues<ProfileSection>())
            profile.Sections[section] = new string('漢', 50_000);
        var read = profile.Copy();
        Check.True("Grenzen: Name", Encoding.UTF8.GetByteCount(read.Name) <= CharacterProfile.NameLimit);
        Check.True(
            "Grenzen: Texte",
            read.Sections.Values.All(text => Encoding.UTF8.GetByteCount(text) is > CharacterProfile.SectionLimit - 3 and <= CharacterProfile.SectionLimit));

        // Bis zum Rand gefüllt mit Text, der sich nicht zusammendrücken lässt.
        var random = new Random(9);
        string Noise(int bytes) => new([.. Enumerable.Range(0, bytes / 3).Select(_ => (char)random.Next(0x4E00, 0x9FFF))]);
        var biggest = new CharacterProfile
        {
            Name = Noise(CharacterProfile.NameLimit), Title = Noise(CharacterProfile.TitleLimit),
            Currently = Noise(CharacterProfile.StatusTextLimit), OutOfCharacter = Noise(CharacterProfile.StatusTextLimit),
        };
        foreach (var field in Enum.GetValues<ProfileField>())
            biggest.Fields[field] = Noise(CharacterProfile.FieldLimit);
        foreach (var section in Enum.GetValues<ProfileSection>())
            biggest.Sections[section] = Noise(CharacterProfile.SectionLimit);
        for (var i = 0; i < CharacterProfile.MaxGlances; i++)
            biggest.Glances.Add(new ProfileGlance { Title = Noise(CharacterProfile.GlanceTitleLimit), Text = Noise(CharacterProfile.GlanceTextLimit) });
        Check.Equal("Grenzen: das größte Profil geht durch", Json(ProfileCode.Read(CodeOf(biggest)).Profile!.Profile), Json(biggest));

        Check.True("Leeres Profil", new CharacterProfile().IsEmpty && new CharacterProfile { Name = "  ", Color = 5 }.IsEmpty);
        Check.True("Volles Profil", !Full().IsEmpty && !new CharacterProfile { Status = RoleplayStatus.InCharacter }.IsEmpty);
        Check.Equal("Name: aus dem Profil", Full().NameOr("Aria Wind"), "Aria \"Sturm\" Wind");
        Check.Equal("Name: sonst der des Charakters", new CharacterProfile { Name = " " }.NameOr("Aria Wind"), "Aria Wind");
        Check.Equal("Symbole: keines doppelt", ProfileIcons.All.Distinct().Count(), ProfileIcons.All.Count);
        Check.Equal("Symbole: unbekannte", ProfileIcons.Valid(-1), ProfileIcons.Default);
    }

    private static void OwnProfiles()
    {
        var book = new ProfileBook();
        Check.Equal("Eigene: anfangs keine", book.ActiveOf(Aria), null);
        var first = book.Add(Aria, new CharacterProfile { Name = "Erste" });
        var second = book.Add(Aria, new CharacterProfile { Name = "Zweite" });
        var other = book.Add(Bo, new CharacterProfile { Name = "Bo" });
        Check.Equal("Eigene: das neue gilt", book.ActiveOf(Aria), second);
        Check.Equal("Eigene: je Charakter", (book.OwnOf(Aria).Count, book.OwnOf(Bo).Count, book.OwnOf(5).Count), (2, 1, 0));

        var version = book.Version;
        book.Activate(first);
        Check.True("Eigene: Wechsel zählt als Änderung", book.Version > version);
        Check.Equal("Eigene: Wechsel", (book.ActiveOf(Aria), book.ActiveOf(Bo)), (first, other));

        var read = ProfileBook.Read(book.Write());
        Check.Equal("Eigene: auch nach dem Laden", (read.ActiveOf(Aria)?.Id, read.ActiveOf(Aria)?.Profile.Name), (first.Id, "Erste"));

        book.Remove(first);
        Check.Equal("Eigene: nach dem Löschen gilt ein anderes", book.ActiveOf(Aria), second);
        book.Remove(second);
        Check.Equal("Eigene: keines mehr", book.ActiveOf(Aria), null);
        Check.Equal("Eigene: andere Charaktere bleiben", book.ActiveOf(Bo), other);
    }

    private static void Directory()
    {
        var book = new ProfileBook();
        Check.Equal("Verzeichnis: unbekannt", book.Find("Aria Wind", "Shiva"), null);
        var person = book.Meet("Aria Wind", "Shiva");
        person.Notes = "Schuldet mir Gil.";
        person.Relation = Relation.Business;
        Check.Equal("Verzeichnis: dieselbe Person", book.Meet("Aria Wind", "Shiva"), person);

        book.Take(new SharedProfile("Aria Wind", "Shiva", Day, Full()));
        Check.Equal("Verzeichnis: Notizen bleiben beim Übernehmen", (person.Notes, person.Relation, person.ProfileDate), ("Schuldet mir Gil.", Relation.Business, Day));
        Check.Equal("Verzeichnis: ohne Welt eindeutig", book.Find("Aria Wind", null), person);
        Check.Equal("Verzeichnis: andere Welt", book.Find("Aria Wind", "Odin"), null);

        book.Take(new SharedProfile("Aria Wind", "Odin", Day, new CharacterProfile { Name = "Zora" }));
        Check.Equal("Verzeichnis: ohne Welt mehrdeutig", book.Find("Aria Wind", ""), null);
        book.Take(new SharedProfile("Xaver Yps", "Odin", Day, new CharacterProfile { Name = "Bernd" }));
        Check.Equal(
            "Verzeichnis: nach dem Namen der Figur sortiert", string.Join("|", book.People.Select(p => p.Profile!.Name)),
            "Aria \"Sturm\" Wind|Bernd|Zora");

        book.Forget(person);
        Check.Equal("Verzeichnis: vergessen", book.Find("Aria Wind", "Shiva"), null);
    }

    private static void BookOnDisk()
    {
        var book = new ProfileBook();
        book.Add(Aria, Full());
        book.Take(new SharedProfile("Bo Berg", "Odin", Day, Full()));
        var noted = book.Meet("Cem Tal", "Odin");
        noted.Relation = Relation.Enemy;
        noted.Notes = "Vorsicht!\n\nLügt.";
        book.Meet("Nur Angesehen", "Odin");

        var text = book.Write().ToString();
        var read = ProfileBook.Read(JObject.Parse(text));
        Check.Equal("Datei: gleich nach dem Laden", read.Write().ToString(), text);
        Check.Equal("Datei: Notizen", (read.Find("Cem Tal", "Odin")?.Notes, read.Find("Cem Tal", "Odin")?.Relation), ("Vorsicht!\n\nLügt.", Relation.Enemy));
        Check.Equal("Datei: leere Einträge fallen weg", read.Find("Nur Angesehen", "Odin"), null);

        // Von Hand Verbogenes darf nur sich selbst kosten.
        var file = JObject.Parse(text);
        ((JArray)file["own"]!).Add(new JObject { ["character"] = "keine Zahl", ["profile"] = new JObject() });
        ((JArray)file["own"]!).Add("Text");
        ((JArray)file["people"]!).Add(new JObject { ["notes"] = "ohne Namen" });
        ((JArray)file["people"]!).Add(new JObject { ["name"] = "Eva Bach", ["relation"] = "Rival", ["date"] = 5 });
        read = ProfileBook.Read(file);
        Check.Equal("Datei: Rest bleibt", (read.OwnOf(Aria).Count, read.People.Count), (1, 3));
        Check.Equal("Datei: unbekannte Beziehung", read.Find("Eva Bach", null)?.Relation, Relation.None);
        Check.Equal("Datei: leer", ProfileBook.Read([]).People.Count, 0);
    }

    private static void Store()
    {
        var folder = System.IO.Directory.CreateTempSubdirectory("rpc-profile").FullName;
        try
        {
            var log = DispatchProxy.Create<IPluginLog, Silent>();
            var path = Path.Combine(folder, "unter", "profiles.json");
            var store = new ProfileStore(path, log);
            store.Book.Add(Aria, Full());
            store.Save();
            Check.True("Speichern: Datei ist da", File.Exists(path) && !File.Exists(path + ".tmp"));
            Check.Equal("Speichern: Inhalt", Json(new ProfileStore(path, log).Book.ActiveOf(Aria)!.Profile), Json(Full()));

            var written = File.GetLastWriteTimeUtc(path).AddHours(-1);
            File.SetLastWriteTimeUtc(path, written);
            store.Save();
            Check.Equal("Speichern: ohne Änderung nicht", File.GetLastWriteTimeUtc(path), written);

            // Eine unlesbare Datei wird aufgehoben, bevor sie jemand überschreibt.
            File.WriteAllText(path, "{ kaputt");
            store = new ProfileStore(path, log);
            Check.True("Speichern: nach unlesbarer Datei leer", store.Book.ActiveOf(Aria) is null);
            store.Book.Add(Bo, new CharacterProfile { Name = "Bo" });
            store.Save();
            var kept = System.IO.Directory.GetFiles(Path.GetDirectoryName(path)!, "*.broken");
            Check.Equal("Speichern: Unlesbares aufgehoben", kept.Length == 1 ? File.ReadAllText(kept[0]) : null, "{ kaputt");
            Check.Equal("Speichern: danach geht es weiter", new ProfileStore(path, log).Book.ActiveOf(Bo)?.Profile.Name, "Bo");
        }
        finally
        {
            System.IO.Directory.Delete(folder, recursive: true);
        }
    }

    // Jedes Zeichen ist eins breit.
    private static float Measure(string text) => text.Length;

    private static void Wrapping()
    {
        Check.Equal("Umbruch: kurz", Wrap("Hallo Welt", 10), "Hallo Welt");
        Check.Equal("Umbruch: am Wort", Wrap("Hallo schöne Welt", 12), "Hallo schöne\nWelt");
        Check.Equal("Umbruch: Absätze bleiben", Wrap("Eins zwei\n\ndrei vier", 5), "Eins\nzwei\n\ndrei\nvier");
        Check.Equal("Umbruch: langes Wort", Wrap("ab Donaudampfschiff cd", 6), "ab\nDonaudampfschiff\ncd");
        Check.Equal("Umbruch: leer", Wrap("", 6), "");

        static string Wrap(string text, float width)
        {
            var wrapped = new WrappedText();
            wrapped.Set(text);
            wrapped.Wrap(width, Measure);
            Check.Equal($"Umbruch: Text von \"{text}\" bleibt", wrapped.Plain, text);
            Check.Equal($"Umbruch: Länge von \"{text}\" bleibt", wrapped.Shown.Length, text.Length);
            return wrapped.Shown;
        }
    }

    private static void EditingWrapped()
    {
        var text = new WrappedText();
        text.Set("Hallo schöne Welt");
        text.Wrap(12, Measure);

        text.Edit("Hallo sehr schöne\nWelt");
        Check.Equal("Tippen: Umbruch bleibt einer", text.Plain, "Hallo sehr schöne Welt");
        text.Wrap(12, Measure);
        Check.Equal("Tippen: neu umbrochen", text.Shown, "Hallo sehr\nschöne Welt");

        text.Edit("Hallo sehr\nschöne Welt\n");
        Check.Equal("Tippen: Absatz am Ende", text.Plain, "Hallo sehr schöne Welt\n");
        text.Edit("Hallo sehr\nschöne\n\nWelt\n");
        Check.Equal("Tippen: Absatz in der Mitte", text.Plain.Count(letter => letter == '\n') >= 2, true);
        text.Edit("");
        Check.Equal("Tippen: alles gelöscht", text.Plain, "");

        // Wer ein Leerzeichen durch Enter ersetzt, meint einen Absatz.
        text.Set("eins zwei drei");
        text.Wrap(9, Measure);
        Check.Equal("Tippen: Ausgangslage", text.Shown, "eins zwei\ndrei");
        text.Edit("eins\nzwei\ndrei");
        Check.Equal("Tippen: eigener Absatz", text.Plain, "eins\nzwei drei");
    }

    /// <summary>Zufällig tippen und löschen: Der gemeinte Text muss immer stimmen.</summary>
    private static void RandomEdits()
    {
        var random = new Random(3);
        const string letters = "abc de  f";
        for (var round = 0; round < 200; round++)
        {
            var text = new WrappedText();
            var meant = string.Empty;
            for (var step = 0; step < 60; step++)
            {
                text.Wrap(random.Next(3, 20), Measure);
                Check.Equal("Zufällig: umbrochen", text.Plain, meant);
                Check.Equal("Zufällig: Länge", text.Shown.Length, meant.Length);

                // Wie im Textfeld: Getippt wird in den umbrochenen Text.
                var at = random.Next(meant.Length + 1);
                var cut = random.Next(3) == 0 ? random.Next(Math.Min(4, meant.Length - at + 1)) : 0;
                var typed = cut > 0 ? "" : letters[random.Next(letters.Length)] is var letter && letter == 'f' ? "x" : letter.ToString();
                text.Edit(text.Shown.Remove(at, cut).Insert(at, typed));
                meant = meant.Remove(at, cut).Insert(at, typed);
            }
        }
    }

    private static void NamesInChat()
    {
        var book = new ProfileBook();
        var own = new CharacterProfile { Name = "Die Klinge", Color = 0xFF0000 };
        var on = true;
        var names = new RpNames(() => book, () => own, () => on);
        book.Take(new SharedProfile("Bo Berg", "Odin", Day, new CharacterProfile { Name = "Bär", Color = 0x00FF00 }));
        book.Take(new SharedProfile("Cem Tal", "Odin", Day, new CharacterProfile { Title = "Ohne Namen" }));

        ChatEntry Entry(XivChatType type, string sender, string? world, bool isOwn = false) =>
            new(1, new DateTime(2026, 12, 30), type, sender, world, "Hallo") { IsOwn = isOwn };

        Check.Equal("RP-Name: bekannt", names.Of(Entry(XivChatType.Say, "Bo Berg", "Odin")), new RpName("Bär", 0x00FF00));
        Check.Equal("RP-Name: andere Welt", names.Of(Entry(XivChatType.Say, "Bo Berg", "Shiva")), null);
        Check.Equal("RP-Name: im Profil keiner", names.Of(Entry(XivChatType.Say, "Cem Tal", "Odin")), null);
        Check.Equal("RP-Name: unbekannt", names.Of(Entry(XivChatType.Say, "Eva Bach", "Odin")), null);
        Check.Equal("RP-Name: eigener", names.Of(Entry(XivChatType.Say, "Aria Wind", null, isOwn: true)), new RpName("Die Klinge", 0xFF0000));
        Check.Equal("RP-Name: Geflüstertes nennt den Empfänger", names.Of(Entry(XivChatType.TellOutgoing, "Bo Berg", "Odin", isOwn: true)), new RpName("Bär", 0x00FF00));
        Check.Equal("RP-Name: nicht in Emotes des Spiels", names.Of(Entry(XivChatType.StandardEmote, "Bo Berg", "Odin")), null);
        Check.Equal("RP-Name: nicht in Meldungen", names.Of(Entry(XivChatType.SystemMessage, "", null)), null);

        var shape = names.Shape;
        book.Changed();
        Check.True("RP-Name: Änderung misst neu", names.Shape != shape && names.Shape != 0);
        on = false;
        Check.Equal("RP-Name: ausgeschaltet", (names.Of(Entry(XivChatType.Say, "Bo Berg", "Odin")), names.Shape), (null, 0));
    }

    private static void Looks()
    {
        foreach (var color in ProfileStyle.NameColors.Append(0).Append(0xFFFFFF).Append(0x123456))
        {
            var shown = ProfileStyle.FromRgb(color);
            Check.Equal($"Farbe {color:X6}: hin und zurück", ProfileStyle.ToRgb(new(shown.X, shown.Y, shown.Z)), color);
        }

        foreach (var color in ProfileStyle.NameColors)
            Check.Equal($"Farbe {color:X6}: hell genug", ProfileStyle.NameColor(color), ProfileStyle.FromRgb(color));

        for (var color = 0; color <= 0xFFFFFF; color += 0x010307)
        {
            var name = ProfileStyle.NameColor(color);
            Check.True($"Farbe {color:X6}: lesbar", 0.30f * name.X + 0.59f * name.Y + 0.11f * name.Z > 0.41f);
        }

        Check.Equal("Farbe: ohne eigene die übliche", ProfileStyle.NameColor(null), Theme.Gold);
        Check.Equal("Vorschau: kurz", ProfileTip.Shorten("  Kurz.\nZwei. "), "Kurz. Zwei.");
        var shortened = ProfileTip.Shorten(string.Concat(Enumerable.Repeat("Wort ", 100)));
        Check.True("Vorschau: endet am Wort", shortened.EndsWith("Wort …") && shortened.Length <= 262);
        var emoji = ProfileTip.Shorten("a" + string.Concat(Enumerable.Repeat("😀", 200)));
        Check.True("Vorschau: kein halbes Emoji", !char.IsHighSurrogate(emoji[^3]) && emoji.EndsWith(" …"));
        Check.True("Vorschau: ohne Leerzeichen", ProfileTip.Shorten(new string('漢', 900)).Length <= 262);
    }

    private static void Texts()
    {
        var before = L.Current;
        foreach (var language in new[] { UiLanguage.German, UiLanguage.English, UiLanguage.French, UiLanguage.Japanese })
        {
            L.Current = language;
            Distinct(Enum.GetValues<ProfileField>().Select(L.FieldName), "Angaben");
            Distinct(Enum.GetValues<ProfileSection>().Select(L.SectionName), "Abschnitte");
            Distinct(Enum.GetValues<ProfileSection>().Select(L.SectionHint), "Hinweise");
            Distinct(Enum.GetValues<RoleplayStatus>().Select(L.StatusName), "Zustände");
            Distinct(Enum.GetValues<Relation>().Select(L.RelationName), "Beziehungen");
            Distinct(Enum.GetValues<ProfileCodeProblem>().Where(p => p != ProfileCodeProblem.None).Select(L.CodeProblem), "Fehler");
            Distinct(Enum.GetValues<ProfileTrait>().SelectMany<ProfileTrait, string>(trait => [L.TraitLeft(trait), L.TraitRight(trait)]), "Wesenszüge");
        }

        L.Current = before;

        void Distinct(IEnumerable<string> texts, string what)
        {
            var all = texts.ToList();
            Check.True($"{what} in {L.Current}: vollständig", all.All(text => text.Length > 0 && text != "?"));
            Check.Equal($"{what} in {L.Current}: unterscheidbar", all.Distinct().Count(), all.Count);
        }
    }

    /// <summary>Ein Protokoll, das alles verschluckt.</summary>
    public class Silent : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => null;
    }
}
