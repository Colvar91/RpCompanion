using System.Reflection;
using System.Text;
using Dalamud.Game.Text;
using Dalamud.Plugin.Services;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Tests;

/// <summary>Der Chat überdauert ein Update des Plugins.</summary>
public static class SessionTests
{
    private static readonly DateTime Evening = new(2027, 1, 1, 20, 15, 30, 250, DateTimeKind.Local);

    public static void Run()
    {
        EverythingComesBack();
        OtherVersions();
        EveryLinkHasAName();
        MemoryIsEmptyAfterwards();
        NewLoginStartsEmpty();
        UnreadableStartsEmpty();
        LongMessageContinues();
        ClosedConversationsStayClosed();
        WrittenTexts();
        LettersStay();
        SmallParts();
    }

    private static ChatEntry Line(long id, XivChatType type, string name, string text) =>
        new(id, Evening.AddMinutes(id), type, name, "Phoenix", text) { SenderWorldId = 56 };

    private static SessionSnapshot Again(SessionSnapshot session) => SessionSnapshot.FromBytes(session.ToBytes())!;

    private static void EverythingComesBack()
    {
        var entry = Line(7, XivChatType.Say, "Kira Falkenau", "Aria, schau: Köttbullar <pos> https://a.de \"いいね\" \uE0BB…")
            with
            {
                LastId = 9,
                LastTime = Evening.AddSeconds(8),
                LastPartLength = 12,
                IsMention = true,
                MentionId = 8,
                IsComplete = true,
                Distance = float.PositiveInfinity,
                Links =
                [
                    new PlayerLink(0, 4, "Aria Sturm", null, 0),
                    new ItemLink(13, 10, 4711, true),
                    new MapLink(24, 5, 132, 2, -1234, 5678),
                    new PartyLink(30, 3, 99),
                    new UrlLink(30, 12, "https://a.de"),
                ],
            };
        var divider = Dividers.Create(10, Evening, "Neue Gruppe");
        var unknown = Line(11, (XivChatType)9999, string.Empty, string.Empty) with { SenderWorld = null, IsOwn = true, Distance = 3.5f };
        var tab = Guid.NewGuid();
        var session = new SessionSnapshot
        {
            Character = ulong.MaxValue,
            LastId = 11,
            Entries = [entry, divider, unknown],
            ReadMentions = [8],
            Conversations = [new KeptConversation("Kira Falkenau", "Phoenix", 56, 9, WindowOpen: true, Waiting: false)],
            SeenInTab = new Dictionary<Guid, long> { [tab] = 10 },
            ActiveTab = tab,
            ActiveConversation = 0,
            WhisperWindows = [null, new KeptPerson("Bo Stein", null)],
            Drafts = new Dictionary<string, string> { [""] = "Zeile eins\nund zwei", ["/tell Kira Falkenau@Phoenix"] = "Kommst du?" },
            Sent = new Dictionary<string, List<string>> { [""] = ["eins", "zwei"] },
            Pseudonyms = new Dictionary<string, int> { ["Kira Falkenau"] = 3 },
            Snooped = new KeptPerson("Bo Stein", "Odin"),
            SnooperPinned = true,
            Persons = [new KnownPerson("Kira Falkenau", "Phoenix", 56, 18014398509481985, 42)],
        };

        var again = Again(session);
        Check.Equal("Update: Zahl der Nachrichten", again.Entries.Count, 3);
        for (var i = 0; i < again.Entries.Count; i++)
        {
            // Listen vergleicht ein Record nur danach, ob es dieselbe ist.
            Check.True($"Update: Links {i}", again.Entries[i].Links.SequenceEqual(session.Entries[i].Links));
            Check.Equal($"Update: Nachricht {i}", again.Entries[i] with { Links = [] }, session.Entries[i] with { Links = [] });
        }

        Check.Equal("Update: Charakter", again.Character, ulong.MaxValue);
        Check.Equal("Update: letzte Nummer", again.LastId, 11);
        Check.True("Update: gelesene Ansprachen", again.ReadMentions.SequenceEqual([8L]));
        Check.True("Update: Gespräche", again.Conversations.SequenceEqual(session.Conversations));
        Check.Equal("Update: gelesen im Tab", again.SeenInTab[tab], 10);
        Check.Equal("Update: offener Tab", (again.ActiveTab, again.ActiveConversation), (tab, 0));
        Check.True("Update: Fenster", again.WhisperWindows.SequenceEqual(session.WhisperWindows));
        Check.Equal("Update: Entwurf", again.Drafts[""], "Zeile eins\nund zwei");
        Check.Equal("Update: Entwurf im Gespräch", again.Drafts["/tell Kira Falkenau@Phoenix"], "Kommst du?");
        Check.True("Update: Gesendetes", again.Sent[""].SequenceEqual(["eins", "zwei"]));
        Check.Equal("Update: Deckname", again.Pseudonyms["Kira Falkenau"], 3);
        Check.Equal("Update: Snooper", (again.Snooped, again.SnooperPinned), (new KeptPerson("Bo Stein", "Odin"), true));
        Check.True("Update: Kennungen", again.Persons.SequenceEqual(session.Persons));
    }

    private static void OtherVersions()
    {
        SessionSnapshot? Read(string json) => SessionSnapshot.FromBytes(System.Text.Encoding.UTF8.GetBytes(json));

        // Eine neuere Version kennt mehr, eine ältere weniger.
        var more = Read("""{"Character":5,"Hut":{"Farbe":[1,2]},"Entries":[{"Id":3,"Text":"Hallo","Type":10,"SenderName":"Bo","Laune":"gut"}]}""")!;
        Check.Equal("Andere Version: Unbekanntes stört nicht", (more.Character, more.Entries[0].Text), (5UL, "Hallo"));
        Check.Equal("Andere Version: Fehlendes behält den Anfangswert",
            (more.Entries[0].LastId, more.Entries[0].MentionId, more.Entries[0].LastPartLength, more.Entries[0].Links.Count), (3L, 3L, 5, 0));
        Check.Equal("Andere Version: fehlende Listen sind leer", more.Conversations.Count + more.Drafts.Count + more.SeenInTab.Count, 0);
    }

    private static void EveryLinkHasAName()
    {
        // Ein neuer Link ohne Namen ließe das Sichern scheitern, und der ganze Chat wäre weg.
        var named = typeof(ChatLink).GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonDerivedTypeAttribute), false)
            .Cast<System.Text.Json.Serialization.JsonDerivedTypeAttribute>().Select(attribute => attribute.DerivedType).ToHashSet();
        foreach (var type in typeof(ChatLink).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ChatLink))))
            Check.True($"Update: {type.Name} hat einen Namen", named.Contains(type));
    }

    private static void MemoryIsEmptyAfterwards()
    {
        Check.True("Speicher: nach dem Spielstart leer", SessionMemory.Take(null!) is null);
        SessionMemory.Keep(new SessionSnapshot { Character = 7 });
        Check.Equal("Speicher: nach dem Update da", SessionMemory.Take(null!)?.Character, 7UL);
        Check.True("Speicher: danach wieder leer", SessionMemory.Take(null!) is null);
    }

    /// <summary>War das Plugin beim Aus- und Einloggen gar nicht an, beginnt der Chat trotzdem leer.</summary>
    private static void NewLoginStartsEmpty()
    {
        const long Minute = 60_000;
        var kept = Again(new SessionSnapshot { Character = 7, KeptAt = 1000, GameLines = 500 });
        Check.True("Neu eingeloggt: Der Spielchat zählt von vorn", kept.IsFromEarlierLogin(1000 + Minute, 40));
        Check.True("Neu eingeloggt: nicht, wenn er weiterzählt", !kept.IsFromEarlierLogin(1000 + 60 * Minute, 520));
        Check.True("Neu eingeloggt: nicht, wenn nichts dazukam", !kept.IsFromEarlierLogin(1000 + Minute, 500));
        Check.True("Neu eingeloggt: nicht bei einem schnellen Update", !kept.IsFromEarlierLogin(1000 + 8000, 3));
        Check.True("Neu eingeloggt: nicht, wenn das Spiel nichts verrät", !kept.IsFromEarlierLogin(1000 + Minute, null));
        Check.True("Neu eingeloggt: nicht ohne Stand von vorher",
            !(kept with { GameLines = null }).IsFromEarlierLogin(1000 + Minute, 40));
        Check.True("Neu eingeloggt: nicht nach einer älteren Version",
            !new SessionSnapshot { Character = 7 }.IsFromEarlierLogin(1000 + Minute, 40));
    }

    /// <summary>Ein unlesbarer Chat darf das Plugin nach einem Update nicht am Starten hindern.</summary>
    private static void UnreadableStartsEmpty()
    {
        var kept = Encoding.UTF8.GetString(new SessionSnapshot { Entries = [Line(1, XivChatType.Say, "Kira Falkenau", "Hallo")] }.ToBytes());
        Check.True("Unlesbar: Probe enthält den Text", kept.Contains("\"Text\"", StringComparison.Ordinal));
        string[] broken = [kept.Replace("\"Text\"", "\"Words\""), kept.Replace("\"Hallo\"", "null"), kept[..^5], "[]", "{\"Entries\":[null]}"];
        foreach (var text in broken)
        {
            AppDomain.CurrentDomain.SetData("RpCompanion.Session", Encoding.UTF8.GetBytes(text));
            _ = SessionMemory.Take(DispatchProxy.Create<IPluginLog, MessengerTests.Silent>());
            Check.True("Unlesbar: danach ist er weg", SessionMemory.Take(null!) is null);
        }
    }

    private static void LongMessageContinues()
    {
        // Das Update kommt mitten in einem langen Beitrag.
        List<ChatEntry> entries = [Line(1, XivChatType.Say, "Kira Falkenau", "Sie setzt sich (1/2)")];
        entries = [.. Again(new SessionSnapshot { Entries = entries }).Entries];
        MessageMerger.Append(entries, Line(2, XivChatType.Say, "Kira Falkenau", "und lächelt. (2/2)") with { Time = Evening.AddMinutes(1).AddSeconds(3) });
        Check.Equal("Update: langer Beitrag wächst weiter", (entries.Count, entries[0].Text), (1, "Sie setzt sich und lächelt."));
    }

    private static void ClosedConversationsStayClosed()
    {
        List<ChatEntry> entries =
        [
            Line(1, XivChatType.TellIncoming, "Kira Falkenau", "Hallo"),
            Line(2, XivChatType.TellIncoming, "Bo Stein", "Na?"),
        ];
        var list = new ConversationList();
        list.Restore([new Conversation(new KeptConversation("Bo Stein", "Phoenix", 56, 1, true, false))], 2);
        list.Update(entries.ToList(), messenger: true);
        Check.Equal("Gespräche: nur das offene ist wieder da", string.Join(",", list.Open.Select(open => open.Name)), "Bo Stein");
        Check.Equal("Gespräche: mit seinem Stand", (list.Open[0].SeenId, list.Open[0].WindowOpen, list.Open[0].WorldId, list.Open[0].Tab.SendCommand),
            (1L, true, 56U, "/tell Bo Stein@Phoenix"));

        entries.Add(Line(3, XivChatType.TellIncoming, "Kira Falkenau", "Noch da?"));
        list.Update(entries.ToList(), messenger: true);
        Check.Equal("Gespräche: Neues öffnet wie immer", list.Open.Count, 2);

        // Jemand flüstert, bevor der alte Stand zurück ist.
        var quick = new ConversationList();
        quick.Update([Line(3, XivChatType.TellIncoming, "Bo Stein", "Schnell!")]);
        quick.Restore([new Conversation(new KeptConversation("Bo Stein", "Phoenix", 56, 1, false, false))], 2);
        Check.Equal("Gespräche: keins doppelt", (quick.Open.Count, quick.Open[0].SeenId), (1, 1L));
    }

    private static void WrittenTexts()
    {
        var before = new InputHistory();
        before.Add("eins");
        before.Add("zwei");
        before.Add("geheim", "/tell Bo Stein@Odin");

        var after = new InputHistory();
        after.Add("drei");
        after.Restore(before.Keep());
        Check.Equal("Gesendetes: das Neueste zuerst", after.Older("x"), "drei");
        Check.Equal("Gesendetes: dann das von vorher", after.Older("x"), "zwei");
        Check.Equal("Gesendetes: und weiter", after.Older("x"), "eins");
        Check.Equal("Gesendetes: der Entwurf bleibt", (after.Newer(), after.Newer(), after.Newer()), ("zwei", "drei", "x"));
        Check.Equal("Gesendetes: Gespräche getrennt", after.Older("", "/tell Bo Stein@Odin"), "geheim");
    }

    private static void LettersStay()
    {
        var before = new NameMask(() => "Person") { OwnName = "Aria Sturm", Enabled = true };
        _ = before.Name("Kira Falkenau");
        _ = before.Name("Bo Stein");

        var after = new NameMask(() => "Person") { OwnName = "Aria Sturm", Enabled = true };
        after.Restore(before.Keep());
        Check.Equal("Decknamen: Bo bleibt C", after.Name("Bo Stein"), "Person C");
        Check.Equal("Decknamen: Kira bleibt B", after.Name("Kira Falkenau"), "Person B");
        Check.Equal("Decknamen: man selbst bleibt A", after.Name("Aria Sturm"), "Person A");
        Check.Equal("Decknamen: Neue zählen weiter", after.Name("Cem Hart"), "Person D");
        Check.Equal("Decknamen: auch der Vorname im Text",
            after.Apply(Line(1, XivChatType.Say, "Cem Hart", "Kira und Aria!"), false).Text, "Person B und Person A!");

        // Gleich nach dem Update steht der eigene Name noch nicht fest.
        var early = new NameMask(() => "Person") { Enabled = true };
        early.Restore(before.Keep());
        early.OwnName = "Aria Sturm";
        Check.Equal("Decknamen: auch wenn der eigene Name erst später kommt",
            early.Apply(Line(1, XivChatType.Say, "Bo Stein", "Aria?"), false).Text, "Person A?");
    }

    private static void SmallParts()
    {
        var read = new ReadMentions(() => false);
        var seen = Line(4, XivChatType.Say, "Bo Stein", "Aria!") with { IsMention = true };
        var unseen = Line(5, XivChatType.Say, "Bo Stein", "Aria?") with { IsMention = true };
        read.Read(seen, 100_000);
        var later = new ReadMentions(() => false);
        later.Restore(read.Among([seen, unseen]));
        Check.Equal("Ansprache: gelesen bleibt gelesen", later.Glow(seen, 100_001), 0f);
        Check.Equal("Ansprache: ungelesen leuchtet weiter", later.Glow(unseen, 100_001), 1f);

        var snooper = new Snooper();
        snooper.Restore(new KeptPerson("Bo Stein", "Odin"), pinned: true);
        snooper.Follow("Kira Falkenau", "Phoenix");
        Check.Equal("Snooper: bleibt an der Person", snooper.Person, ("Bo Stein", "Odin"));
        snooper = new Snooper();
        snooper.Restore(null, pinned: true);
        Check.True("Snooper: ohne Person nicht festgehalten", !snooper.Pinned);

        var persons = new PersonDirectory();
        persons.Wrote("Kira Falkenau", "Phoenix", 56);
        persons.Identify(new PersonId(1, 2), 99);
        var known = new PersonDirectory();
        known.Restore(persons.Keep());
        Check.Equal("Kennungen: wieder bekannt", known.Find("Kira Falkenau", null, 0), new PersonId(1, 2));
    }
}
