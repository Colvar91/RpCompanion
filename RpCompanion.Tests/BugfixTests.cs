using Dalamud.Game.Text;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Windows;

namespace RpCompanion.Tests;

/// <summary>Gefundene Fehler, damit sie nicht zurückkommen.</summary>
public static class BugfixTests
{
    public static void Run()
    {
        CombatDoesNotPushOutChat();
        AbbreviatedOwnName();
        SameNameOnOtherWorld();
        WhisperDraftSurvivesWorld();
        ChangelogMatchesVersion();
        JapanesePartsMerge();
        ScrolledPlaceSurvivesTrimming();
        LastNumberEndsTheMessage();
        ClosedWhisperLeavesItsDraft();
        PartsNeverLookLikeCommands();
        LongTextKeepsItsCommand();
        UnsentRestIsUnchanged();
        AddressesStartingWithHttp();
        HalvesOfEmoji();
    }

    /// <summary>
    /// Ohne Befehl davor hielte das Spiel einen Teil, der mit "/" beginnt, für einen unbekannten
    /// Befehl, und er käme nie an. Üblich ist das vor allem bei "// bin gleich wieder da".
    /// </summary>
    private static void PartsNeverLookLikeCommands()
    {
        const string start = "Sie lehnt sich an den Tresen und wartet geduldig, bis der Wirt endlich Zeit für sie hat. "
            + "Draußen schlägt der Regen gegen die Scheiben, und irgendwo im Haus fällt eine Tür ins Schloss. "
            + "Niemand sagt ein Wort, nur das Feuer knistert leise im Kamin.";
        foreach (var rest in new[] { "// bin gleich wieder da, muss kurz an die Tür, das Essen kommt gerade", "/ /  " + start, "/" + new string('x', 240) })
        {
            var text = $"{start} {rest}";
            var parts = MessageSplitter.Split(text).Parts;
            Check.True("Schrägstrich: wird geteilt", parts.Count > 1);
            Check.True("Schrägstrich: kein Teil beginnt damit", parts.All(part => !part.Message.StartsWith('/')));
            Check.True("Schrägstrich: hinter einem Befehl stört er nicht", MessageSplitter.Split("/em " + text).Error is null);
        }
    }

    /// <summary>Jeder Teil geht an dieselbe Stelle wie der erste.</summary>
    private static void LongTextKeepsItsCommand()
    {
        var body = string.Join(' ', Enumerable.Repeat("Sie lehnt sich an den Tresen und wartet geduldig.", 12));
        foreach (var command in new[]
                 {
                     " /em ", "  /s ", "/tell  Aria Wind@Shiva ", "/tell Aria  Wind@Shiva ", "/tell Aria Wind@Shiva  ", "/t   Aria   Wind@Shiva ",
                 })
        {
            var text = command + body;
            var parts = MessageSplitter.Split(text).Parts;
            Check.True($"Befehl \"{command}\": wird geteilt", parts.Count > 1);
            Check.True($"Befehl \"{command}\": steht vor jedem Teil", parts.All(part => part.Message.StartsWith(command.Trim() + " ")));
            Check.True($"Befehl \"{command}\": jeder Teil an seiner Stelle", parts.All(part => text.AsSpan(part.Start).StartsWith(part.Source)));
        }

        // An wen eine Antwort geht, kann sich zwischen zwei Teilen ändern; das soll man auch lesen.
        foreach (var command in new[] { "/r ", "/reply ", "/tell <t> ", "/tell  <t> " })
            Check.Equal($"Befehl \"{command}\": Name nötig", MessageSplitter.Split(command + body).Error, L.LongTellNeedsName);
    }

    /// <summary>Nach einem Abbruch kommt der Rest genau so zurück, wie er geschrieben war.</summary>
    private static void UnsentRestIsUnchanged()
    {
        foreach (var body in new[]
                 {
                     new string('x', 600),
                     "https://example.com/" + new string('a', 580),
                     string.Concat(Enumerable.Repeat("彼女は\"Tavern\"で待つ。Aria笑う", 30)),
                     string.Join("  ", Enumerable.Repeat("Sie lehnt sich an den Tresen und wartet geduldig.", 20)),
                 })
        {
            var text = "/em " + body;
            var split = MessageSplitter.Split(text);
            Check.True("Rest: mehrere Teile", split.Parts.Count > 1);
            Check.Equal("Rest: ab dem ersten Teil alles", MessageSplitter.Rest(text, split.Command, split.Parts[0]), text);

            var last = split.Parts[^1];
            Check.Equal("Rest: letzter Teil", MessageSplitter.Rest(text, split.Command, last), "/em " + last.Source);

            var second = MessageSplitter.Rest(text, split.Command, split.Parts[1]);
            Check.True("Rest: ab dem zweiten Teil", second.StartsWith("/em " + split.Parts[1].Source) && text.EndsWith(second[4..]));
        }
    }

    /// <summary>"httpbin.org" beginnt nur zufällig wie ein Protokoll und braucht trotzdem eines.</summary>
    private static void AddressesStartingWithHttp()
    {
        string Url(string text) => ChatLinks.WithUrls([], text).OfType<UrlLink>().Single().Url;
        Check.Equal("Adresse: httpbin.org", Url("Siehe httpbin.org."), "https://httpbin.org");
        Check.Equal("Adresse: https.me", Url("https.me/aria"), "https://https.me/aria");
        Check.Equal("Adresse: mit Protokoll", Url("HTTP://example.com/a"), "HTTP://example.com/a");
        Check.Equal("Adresse: Protokoll erst später", Url("example.de/?u=https://a.de"), "https://example.de/?u=https://a.de");
    }

    /// <summary>
    /// Nach "(3/3)" ist Schluss, auch wenn die Teile davor fehlen, etwa weil das Plugin erst
    /// danach geladen wurde. Was gleich darauf kommt, ist eine neue Nachricht.
    /// </summary>
    private static void LastNumberEndsTheMessage()
    {
        var start = new DateTime(2026, 1, 1, 20, 0, 0);
        List<ChatEntry> Sent(params string[] texts)
        {
            var entries = new List<ChatEntry>();
            foreach (var text in texts)
            {
                var id = entries.Count + 1;
                MessageMerger.Append(entries, new ChatEntry(id, start.AddSeconds(3 * id), XivChatType.Say, "A B", null, text));
            }

            return entries;
        }

        var full = new string('x', 300);
        Check.Equal("Letzte Nummer: danach etwas Neues", Sent($"{full} (3/3)", "Und sie geht.").Count, 2);
        Check.Equal("Letzte Nummer: danach eine neue Zählung", Sent($"{full} (3/3)", $"{full} (1/2)", "Ende. (2/2)").Count, 2);
        Check.Equal("Letzte Nummer: davor gehört es zusammen", Sent($"{full} (1/2)", $"{full} (2/2)").Count, 1);
    }

    /// <summary>Nach dem Schließen geht der Entwurf an ein neues Gespräch mit derselben Person.</summary>
    private static void ClosedWhisperLeavesItsDraft()
    {
        var bar = new ChatInputBar(null!, () => { }, CompletionTests.Create(), new InputHistory());
        var closed = new Conversation("Bo Stone", null, 0);
        bar.Select(closed.Tab);
        bar.Draft = "an Bo";
        bar.Forget(closed.Tab);
        bar.Select(new ChatTab());

        bar.Select(new Conversation("Bo Stone", "Odin", 0).Tab);
        Check.Equal("Entwurf: wartet nach dem Schließen auf dieselbe Person", bar.Draft, "an Bo");
    }

    private static void SameNameOnOtherWorld()
    {
        Check.True("Eigener Name: gleiche Welt", OwnName.IsSame("Aria Wind", "Shiva", "Aria Wind", "Shiva"));
        Check.True("Eigener Name: andere Welt ist jemand anderes", !OwnName.IsSame("Aria Wind", "Phoenix", "Aria Wind", "Shiva"));
        Check.True("Eigener Name: Welt unbekannt", OwnName.IsSame("Aria Wind", null, "Aria Wind", "Shiva")
            && OwnName.IsSame("Aria Wind", "Shiva", "Aria Wind", string.Empty));
        Check.True("Eigener Name: anderer Name", !OwnName.IsSame("Bo Stone", "Shiva", "Aria Wind", "Shiva"));
    }

    private static void JapanesePartsMerge()
    {
        int Blocks(string text) => Merged(text).Count;

        List<ChatEntry> Merged(string text)
        {
            var entries = new List<ChatEntry>();
            foreach (var part in MessageSplitter.Split(text).Parts)
            {
                var next = new ChatEntry(entries.Count + 1, DateTime.Now, XivChatType.CustomEmote, "A B", null, part.Source);
                var at = MessageMerger.FindContinued(entries, next);
                if (at >= 0)
                    entries[at] = MessageMerger.Merge(entries[at], next);
                else
                    entries.Add(next);
            }

            return entries;
        }

        Check.Equal("Zusammenfügen: japanisch", Blocks("/em " + new string('あ', 600)), 1);
        Check.Equal(
            "Zusammenfügen: japanisch mit langem Flüsterziel",
            Blocks("/tell Abcdefghijklmn Opqrstuvwxyzab@Cerberus " + new string('あ', 600)),
            1);

        // Beim Empfänger steht derselbe Text wie beim Schreiben, ohne fremde Leerzeichen.
        var japanese = string.Concat(Enumerable.Repeat("彼女はカウンターにもたれて、しばらく見知らぬ人を見つめた。", 30));
        Check.Equal("Zusammenfügen: japanisch ohne Leerzeichen", Merged("/em " + japanese).Single().Text, japanese);
        Check.Equal("Zusammenfügen: japanisch ohne Satzende", Merged("/em " + new string('あ', 600)).Single().Text, new string('あ', 600));
        var german = string.Join(' ', Enumerable.Repeat("Sie lehnt sich an den Tresen und wartet geduldig.", 20));
        Check.Equal("Zusammenfügen: deutsch mit Leerzeichen", Merged("/em " + german).Single().Text, german);

        Check.Equal("Lücke: zwischen Wörtern", MessageSplitter.Gap("Tresen.", "Dann"), " ");
        Check.Equal("Lücke: Japanisch neben Lateinisch", MessageSplitter.Gap("見つめた。", "Aria"), " ");

        // Zwei kurze Nachrichten bleiben getrennt.
        var short1 = new ChatEntry(1, DateTime.Now, XivChatType.Say, "A B", null, new string('あ', 60));
        var short2 = short1 with { Id = 2 };
        Check.Equal("Zusammenfügen: kurz bleibt getrennt", MessageMerger.FindContinued([short1], short2), -1);
    }

    private static void ScrolledPlaceSurvivesTrimming()
    {
        ChatEntry Entry(long id) => new(id, DateTime.Now, XivChatType.Say, "A B", null, "x");
        var before = Enumerable.Range(1, 10).Select(id => Entry(id)).ToList();
        float Removed(IEnumerable<ChatEntry> now, float scroll) =>
            ScrollAnchor.RemovedAbove(before, now.ToList(), _ => 20f, scroll);

        Check.Equal("Scrollen: oben fällt eine weg", Removed(before.Skip(1).Append(Entry(11)), 100), 20f);
        Check.Equal("Scrollen: nur Neues verschiebt nichts", Removed(before.Append(Entry(11)), 100), 0f);
        Check.Equal("Scrollen: weiter unten Entferntes zählt nicht", Removed(before.Where(e => e.Id != 8), 100), 0f);
        Check.Equal("Scrollen: halb sichtbare nur bis zum Rand", Removed(before.Skip(1), 5), 5f);
        Check.Equal(
            "Scrollen: gewachsener Block ist nicht weg",
            Removed(before.Select(e => e.Id == 2 ? e with { Text = "xx" } : e), 100),
            0f);
    }

    private static void ChangelogMatchesVersion()
    {
        var releases = Changelog.Releases;
        var versions = releases.Select(release => Version.Parse(release.Version)).ToList();

        Check.Equal(
            "Änderungen: oberster Eintrag passt zur Versionsnummer",
            releases[0].Version,
            typeof(Configuration).Assembly.GetName().Version!.ToString());
        Check.True("Änderungen: neueste zuerst", versions.SequenceEqual(versions.OrderByDescending(v => v)));
        Check.True("Änderungen: in allen Sprachen ausgefüllt", releases.All(release => release.Changes.Length > 0
            && release.Changes.All(change => new[] { change.De, change.En, change.Fr, change.Ja }
                .All(text => !string.IsNullOrWhiteSpace(text)))));
    }

    private static void CombatDoesNotPushOutChat()
    {
        ChatEntry Entry(long id, XivChatType type) => new(id, DateTime.Now, type, "A B", null, "x");
        var entries = new List<ChatEntry> { Entry(1, XivChatType.Say), Entry(2, XivChatType.CustomEmote) };
        for (var id = 3; id <= 50; id++)
        {
            entries.Add(Entry(id, (XivChatType)41));
            HistoryLimit.Apply(entries, 10);
        }

        Check.Equal("Verlauf: Gespräch bleibt trotz Kampf", string.Join(",", entries.Take(2).Select(e => e.Id)), "1,2");
        Check.Equal("Verlauf: Kampfzeilen begrenzt", entries.Count, 12);
        Check.Equal("Verlauf: neueste Kampfzeilen bleiben", entries[2].Id, 41L);

        for (var id = 51; id <= 70; id++)
        {
            entries.Add(Entry(id, XivChatType.Say));
            HistoryLimit.Apply(entries, 10);
        }

        Check.Equal("Verlauf: auch Gespräch begrenzt", entries.Count(e => e.Type == XivChatType.Say), 10);
        Check.Equal("Verlauf: Reihenfolge bleibt", entries.Select(e => e.Id).SequenceEqual(entries.Select(e => e.Id).Order()), true);
    }

    /// <summary>So stehen Emojis in einem Textfeld, wenn die Eingabehilfe sie hineinschreibt.</summary>
    private static void HalvesOfEmoji()
    {
        byte[] halves = [0xED, 0xA0, 0xBD, 0xED, 0xB8, 0x80];
        byte[] text = [.. "Hallo "u8, .. halves, .. " du"u8];
        Check.Equal("Emoji: letzte Hälfte zuerst", StrayCharacters.LastIn(text), 9);
        Check.Equal("Emoji: dann die andere", StrayCharacters.LastIn(text.AsSpan(0, 9)), 6);
        Check.Equal("Emoji: eine allein am Ende", StrayCharacters.LastIn(halves.AsSpan(0, 3)), 0);
        Check.Equal("Emoji: abgeschnitten", StrayCharacters.LastIn(halves.AsSpan(0, 2)), -1);
        Check.Equal("Emoji: Ersatzzeichen weg", StrayCharacters.Clean(System.Text.Encoding.UTF8.GetString(text)), "Hallo  du");
        foreach (var normal in new[] { "", "a", "Ärger – „ja“…", "こんにちは", "한국어 힣 ퟿", "\uE040\uE041\uE0BB", "😀" })
            Check.Equal($"Emoji: nichts in '{normal}'", StrayCharacters.LastIn(System.Text.Encoding.UTF8.GetBytes(normal)), -1);
    }

    private static void AbbreviatedOwnName()
    {
        foreach (var shown in new[] { "Aria Wind", "A. Wind", "Aria W.", "A. W." })
            Check.True($"Eigener Name: {shown}", OwnName.Matches(shown, "Aria Wind"));

        foreach (var shown in new[] { "Bo Wind", "A. Stein", "Aria", "", "Händler" })
            Check.True($"Nicht der eigene: {shown}", !OwnName.Matches(shown, "Aria Wind"));
    }

    private static void WhisperDraftSurvivesWorld()
    {
        var bar = new ChatInputBar(null!, () => { }, CompletionTests.Create(), new InputHistory());
        var say = new ChatTab();
        var conversation = new Conversation("Aria Wind", null, 0);

        bar.Select(conversation.Tab);
        bar.Draft = "nur für dich";
        conversation.LearnWorld("Shiva");
        bar.Select(conversation.Tab);
        Check.Equal("Entwurf: bleibt, wenn die Welt bekannt wird", bar.Draft, "nur für dich");

        bar.Select(say);
        Check.Equal("Entwurf: nicht im öffentlichen Tab", bar.Draft, "");

        var other = new Conversation("Bo Stone", null, 0);
        bar.Select(other.Tab);
        bar.Draft = "an Bo";
        bar.Select(say);
        other.LearnWorld("Odin");
        bar.Select(other.Tab);
        Check.Equal("Entwurf: auch abgelegt bleibt er", bar.Draft, "an Bo");

        bar.Reset();
        bar.Select(conversation.Tab);
        Check.Equal("Entwurf: nach dem Ausloggen leer", bar.Draft, "");
    }
}
