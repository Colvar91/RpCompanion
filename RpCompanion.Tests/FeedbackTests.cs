using System.Numerics;
using Dalamud.Game.Text;
using Newtonsoft.Json;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Wünsche aus dem ersten Issue: getrennte Systemkanäle, Rede überall, Zeichen einzeln.</summary>
public static class FeedbackTests
{
    public static void Run()
    {
        GameMessageKinds();
        OldConfiguration();
        LimitPerKind();
        QuotesEverywhere();
        HideSingleMarkers();
        DiceInRoleplayTab();
        WatchedChanges();
        ReadMentionsFade();
        ReadMentionsInBlocks();
        ScreenOfWindow();
    }

    private static void DiceInRoleplayTab()
    {
        Check.True("Würfeln: im neuen RP-Tab", ChatTab.Roleplay().Shows((XivChatType)74));

        var old = Load("{\"Version\":4,\"Tabs\":[{\"Preset\":2,\"Channels\":[0]},{\"Name\":\"Meiner\",\"Channels\":[0]}]}");
        Check.True("Würfeln: im bestehenden RP-Tab", old.Tabs[0].Channels.Contains(ChatChannelKind.Dice));
        Check.True("Würfeln: eigene Tabs unverändert", old.Tabs[1].Channels.SetEquals([ChatChannelKind.Say]));

        old.Tabs[0].Channels.Remove(ChatChannelKind.Dice);
        Check.True("Würfeln: abgewählt bleibt es",
            !Load(JsonConvert.SerializeObject(old)).Tabs[0].Channels.Contains(ChatChannelKind.Dice));
    }

    private static ChatEntry Mention(long id, string text, bool mentions) =>
        new(id, new DateTime(2027, 1, 1, 20, 0, 0), XivChatType.Say, "Kira Falkenau", "Phoenix", text) { IsMention = mentions };

    private static void ReadMentionsFade()
    {
        var read = new ReadMentions(() => false);
        var first = Mention(1, "Aria, kommst du?", true);
        var second = Mention(2, "Aria?", true);
        Check.Equal("Ansprache: leuchtet zuerst", read.Glow(first, 5000), 1f);

        read.Read(first, 5000);
        Check.Equal("Ansprache: klingt erst noch ab", read.Glow(first, 5000), 1f);
        Check.Equal("Ansprache: auf halbem Weg", read.Glow(first, 5300), 0.5f);
        Check.Equal("Ansprache: dann gelesen", read.Glow(first, 5600), 0f);
        Check.Equal("Ansprache: und bleibt es", read.Glow(first, 9_999_999), 0f);
        Check.Equal("Ansprache: die nächste leuchtet trotzdem", read.Glow(second, 9000), 1f);

        read.Read(first, 9000);
        Check.Equal("Ansprache: ein zweiter Klick lässt nichts aufleuchten", read.Glow(first, 9000), 0f);

        var still = new ReadMentions(() => true);
        still.Read(first, 5000);
        Check.Equal("Ansprache: ohne Bewegung sofort", still.Glow(first, 5000), 0f);
    }

    private static void ReadMentionsInBlocks()
    {
        var read = new ReadMentions(() => true);
        var block = Mention(1, "Aria, hör zu …", true);
        read.Read(block, 0);

        var longer = MessageMerger.Merge(block, Mention(2, "und dann ging er.", false));
        Check.True("Ansprache im Block: bleibt markiert", longer.IsMention);
        Check.Equal("Ansprache im Block: weiterer Text lässt sie gelesen", read.Glow(longer, 1), 0f);

        var again = MessageMerger.Merge(longer, Mention(3, "Hast du gehört, Aria?", true));
        Check.Equal("Ansprache im Block: neu genannt leuchtet sie wieder", read.Glow(again, 1), 1f);
        read.Read(again, 1);
        Check.Equal("Ansprache im Block: auch das wird gelesen", read.Glow(again, 1), 0f);

        // Erst der zweite Teil nennt den Namen; gelesen war davon noch nichts.
        var late = MessageMerger.Merge(Mention(4, "Sie dreht sich um …", false), Mention(5, "Aria!", true));
        Check.Equal("Ansprache im Block: spät genannt", read.Glow(late, 1), 1f);
    }

    private static void WatchedChanges()
    {
        ChatEntry Tell(long id, string name) =>
            new(id, new DateTime(2026, 12, 20), XivChatType.TellIncoming, name, "Odin", "Hallo");
        var conversations = new ConversationList();
        ChatEntry[] entries = [Tell(1, "Bo Stone")];
        conversations.Update(entries);
        conversations.Close(conversations.Open[0]);
        conversations.Update(entries);
        Check.Equal("Gespräch: geschlossen bleibt es ohne neue Nachricht", conversations.Open.Count, 0);
        conversations.Update([.. entries, Tell(2, "Bo Stone")]);
        Check.Equal("Gespräch: neue Nachricht öffnet es wieder", conversations.Open.Count, 1);
    }

    private static void ScreenOfWindow()
    {
        ScreenArea main = new(Vector2.Zero, new Vector2(1920, 1080));
        ScreenArea second = new(new Vector2(1920, -200), new Vector2(2560, 1440));
        ScreenArea Of(float x, float y) => ScreenBounds.ScreenOf(new Vector2(x, y), new Vector2(500, 300), [main, second]);

        Check.Equal("Bildschirm: Hauptbild", Of(100, 700), main);
        Check.Equal("Bildschirm: zweiter", Of(2500, -100), second);
        Check.Equal("Bildschirm: überlappend zählt der größere Teil", Of(1800, 100), second);
        Check.Equal("Bildschirm: außerhalb der nächste", Of(-900, 400), main);
    }

    private static void GameMessageKinds()
    {
        static void Case(string name, int type, ChatChannelKind expected) =>
            Check.Equal($"Meldungsart: {name}", ChatChannels.KindOf((XivChatType)type), expected);

        Case("Plugin", 1, ChatChannelKind.System);
        Case("System", 57, ChatChannelKind.System);
        Case("Fehler", 60, ChatChannelKind.Error);
        Case("FC-Anmeldung", 70, ChatChannelKind.CompanyNotice);
        Case("FC-Mitteilung", 69, ChatChannelKind.CompanyNotice);
        Case("Spielleiter", 80, ChatChannelKind.System);
        Case("Schaden", 41, ChatChannelKind.Battle);
        Case("Schwächung endet", 49, ChatChannelKind.Battle);
        Case("Kampfsystem", 58, ChatChannelKind.Battle);
        Case("Beute", 62, ChatChannelKind.Loot);
        Case("Erfahrung", 64, ChatChannelKind.Experience);
        Case("Handwerk", 66, ChatChannelKind.Crafting);
        Case("Sammeln", 67, ChatChannelKind.Crafting);
        Case("NPC", 61, ChatChannelKind.Npc);
        Case("Würfeln", 74, ChatChannelKind.Dice);
        Case("Gehilfe", 71, ChatChannelKind.Retainer);
        Case("Gruppensuche", 72, ChatChannelKind.PartyFinder);
        Case("Zielmarkierung", 73, ChatChannelKind.Signs);
        Case("Orchestrion", 76, ChatChannelKind.Orchestrion);
        Case("Nachrichtenbuch", 79, ChatChannelKind.MessageBook);
        Case("Projektion", 54, ChatChannelKind.Glamour);
        Case("Wecker", 55, ChatChannelKind.Alarm);
        Case("Neulings-Chat", 75, ChatChannelKind.NoviceNotice);
        Case("Unbekanntes", 120, ChatChannelKind.Other);

        // In den oberen Bits steht, wen es betrifft.
        Case("Schaden an anderen", 0x12a9, ChatChannelKind.Battle);
        Case("Handwerk anderer", 0x2042, ChatChannelKind.Crafting);

        // Spielerkanäle bleiben, wie sie waren, auch die mit hohen Nummern.
        Case("Sagen", 10, ChatChannelKind.Say);
        Case("Echo", 56, ChatChannelKind.Echo);
        Case("Weltenübergreifend 2", 101, ChatChannelKind.Cwls2);

        // Jede Art hat ihr eigenes Häkchen und ihren eigenen Namen.
        Check.Equal("Meldungsart: keine doppelt", ChatChannels.GameMessages.Distinct().Count(), ChatChannels.GameMessages.Count);
        Check.Equal("Meldungsart: Namen verschieden",
            ChatChannels.GameMessages.Select(ChatChannels.LabelOf).Distinct().Count(), ChatChannels.GameMessages.Count);

        foreach (var type in Enum.GetValues<XivChatType>())
        {
            if (ChatChannels.IsGameMessage(type))
                Check.True($"Meldungsart: {type} hat ein Häkchen", ChatChannels.GameMessages.Contains(ChatChannels.KindOf(type)));

            var isSystem = ChatCategories.Of(type) == ChatCategory.System;
            Check.Equal($"Meldungsart: {type} Kategorie", isSystem,
                type == XivChatType.Echo || ChatChannels.IsGameMessage(type));
            if (ChatChannels.IsGameMessage(type))
            {
                Check.True($"Meldungsart: {type} nicht als Kontaktkreis gefärbt",
                    ChatPalette.KeyFor(type) is not (ChatColor.Linkshell or ChatColor.FreeCompany));
                Check.True($"Meldungsart: {type} nicht in der Textdatei", !ChatLine.BelongsInArchive(type));
            }
        }
    }

    private static Configuration Load(string json)
    {
        var configuration = JsonConvert.DeserializeObject<Configuration>(json)!;
        configuration.EnsureTabs();
        return configuration;
    }

    private static void OldConfiguration()
    {
        // 28 = System, bis Version 2 samt Kampflog und Übrigem.
        var old = Load("{\"Version\":2,\"HideRpMarkers\":true,\"Tabs\":[{\"Name\":\"A\",\"Channels\":[0,28]},{\"Name\":\"B\",\"Channels\":[0]}]}");
        Check.True("Umstellung: Tab zeigt weiter alles",
            old.Tabs[0].Channels.SetEquals(ChatChannels.GameMessages.Prepend(ChatChannelKind.Say)));
        Check.True("Umstellung: andere Tabs unverändert", old.Tabs[1].Channels.SetEquals([ChatChannelKind.Say]));
        Check.True("Umstellung: alle Zeichen weiter verborgen", old.HiddenMarkers.SetEquals(HighlightSegmenter.AllMarks));
        Check.True("Umstellung: alter Schalter erledigt", !old.HideRpMarkers);

        // Danach zählt die neue Wahl, auch nach dem nächsten Start.
        old.Tabs[0].Channels.Remove(ChatChannelKind.Battle);
        old.HiddenMarkers.Remove(RpMark.Quote);
        var again = Load(JsonConvert.SerializeObject(old));
        Check.True("Umstellung: Kampflog bleibt abgewählt", !again.Tabs[0].Channels.Contains(ChatChannelKind.Battle));
        Check.True("Umstellung: Zeichen bleibt sichtbar", !again.HiddenMarkers.Contains(RpMark.Quote));
        Check.Equal("Umstellung: übrige verborgen", again.HiddenMarkers.Count, 3);

        // Aus 0.5.9.0: 28 = System samt Fehlern und FC, 29 = Kampf, 30 = Beute, Handwerk, NPCs.
        var grouped = Load("{\"Version\":3,\"Tabs\":[{\"Name\":\"A\",\"Channels\":[28]},{\"Name\":\"B\",\"Channels\":[30]},{\"Name\":\"C\",\"Channels\":[29]}]}");
        Check.True("Umstellung: nur System", grouped.Tabs[0].Channels.SetEquals(
            [
                ChatChannelKind.System, ChatChannelKind.Error, ChatChannelKind.CompanyNotice,
                ChatChannelKind.Alarm, ChatChannelKind.NoviceNotice,
            ]));
        Check.True("Umstellung: nur Übriges", grouped.Tabs[1].Channels.SetEquals(
            [
                ChatChannelKind.Other, ChatChannelKind.Loot, ChatChannelKind.Experience, ChatChannelKind.Crafting,
                ChatChannelKind.Npc, ChatChannelKind.Dice, ChatChannelKind.Retainer, ChatChannelKind.PartyFinder,
                ChatChannelKind.Signs, ChatChannelKind.Orchestrion, ChatChannelKind.MessageBook, ChatChannelKind.Glamour,
            ]));

        // Bis 0.5.22.0: Wer "Übriges" abgewählt hatte, bekommt nichts davon zurück.
        var recent = Load("{\"Version\":5,\"Tabs\":[{\"Name\":\"A\",\"Channels\":[0,28,31]},{\"Name\":\"B\",\"Channels\":[30]},{\"Name\":\"C\",\"Channels\":[0,34]}]}");
        Check.True("Umstellung 6: Wecker und Neulings-Chat kommen von System", recent.Tabs[0].Channels.SetEquals(
            [ChatChannelKind.Say, ChatChannelKind.System, ChatChannelKind.Error, ChatChannelKind.Alarm, ChatChannelKind.NoviceNotice]));
        Check.True("Umstellung 6: der Rest kommt von Übriges", recent.Tabs[1].Channels.SetEquals(
            [
                ChatChannelKind.Other, ChatChannelKind.Retainer, ChatChannelKind.PartyFinder, ChatChannelKind.Signs,
                ChatChannelKind.Orchestrion, ChatChannelKind.MessageBook, ChatChannelKind.Glamour,
            ]));
        Check.True("Umstellung 6: sonst nichts Neues", recent.Tabs[2].Channels.SetEquals([ChatChannelKind.Say, ChatChannelKind.Experience]));
        recent.Tabs[1].Channels.Remove(ChatChannelKind.PartyFinder);
        Check.True("Umstellung 6: abgewählt bleibt abgewählt",
            !Load(JsonConvert.SerializeObject(recent)).Tabs[1].Channels.Contains(ChatChannelKind.PartyFinder));
        Check.True("Umstellung: nur Kampf", grouped.Tabs[2].Channels.SetEquals([ChatChannelKind.Battle]));

        grouped.Tabs[0].Channels.Remove(ChatChannelKind.Error);
        Check.True("Umstellung: einzeln abgewählt bleibt es",
            !Load(JsonConvert.SerializeObject(grouped)).Tabs[0].Channels.Contains(ChatChannelKind.Error));

        Check.Equal("Neu: anfangs nichts verborgen", Load("{}").HiddenMarkers.Count, 0);
        Check.True("Neu: System-Tab zeigt alle Meldungen",
            Load("{}").Tabs.Single(tab => tab.Preset == TabPreset.System).Shows((XivChatType)41));
    }

    private static void LimitPerKind()
    {
        var entries = new List<ChatEntry>();
        ChatEntry Entry(int type, string text) =>
            new(entries.Count + 1, new DateTime(2026, 12, 19), (XivChatType)type, "", null, text);

        entries.Add(Entry(10, "Hallo"));
        entries.Add(Entry(70, "Aria hat sich angemeldet."));
        for (var i = 0; i < 50; i++)
            entries.Add(Entry(0x12a9, $"Schaden {i}"));

        HistoryLimit.Apply(entries, 10);
        Check.Equal("Grenze: Kampf gekürzt", entries.Count, 12);
        Check.Equal("Grenze: Gespräch bleibt", entries[0].Text, "Hallo");
        Check.Equal("Grenze: Anmeldung bleibt trotz Kampf", entries[1].Text, "Aria hat sich angemeldet.");
        Check.Equal("Grenze: die ältesten gehen", entries[2].Text, "Schaden 40");
    }

    private static string Show(IEnumerable<TextSegment> segments) =>
        string.Join("|", segments.Select(s => $"{(s.IsHighlighted ? "+" : "-")}{s.Text}"));

    private static void QuotesEverywhere()
    {
        static void Case(string name, string text, string expected) =>
            Check.Equal($"Rede überall: {name}", Show(HighlightSegmenter.Actions(text, quotes: true)), expected);

        Case("in Sagen", "Er rief \"Halt!\" und *lief*", "-Er rief |+\"Halt!\"|- und |+*lief*");
        Case("deutsch", "Ja „gut“ so", "-Ja |+„gut“|- so");
        Case("offen", "Er rief \"Halt", "-Er rief \"Halt");
        Case("Maße", "5\" und 6\" breit", "-5\" und 6\" breit");
        Case("leer", "\"\" da", "-\"\" da");
        Case("zwei", "\"a\" \"b\"", "+\"a\"|- |+\"b\"");
        Case("Stern in Rede", "\"so *laut* hier\"", "+\"so *laut* hier\"");
        Check.Equal("Rede überall: ohne eigene Farbe wie bisher",
            Show(HighlightSegmenter.Actions("Er rief \"Halt!\"")), "-Er rief \"Halt!\"");
        Check.Equal("Rede überall: beim Tippen",
            Show(HighlightSegmenter.Input("Er rief \"Halt!\"", quotes: true).Segments), "-Er rief |+\"Halt!\"");

        var random = new Random(5);
        const string alphabet = "ab *<>[]\"„“”«» ";
        for (var n = 0; n < 5000; n++)
        {
            var text = new string(Enumerable.Range(0, random.Next(0, 30))
                .Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
            var segments = HighlightSegmenter.Actions(text, quotes: true);
            Check.Equal("Rede überall: kein Zeichen verloren", string.Concat(segments.Select(s => s.Text)), text);

            // Darf mit keiner Auswahl abstürzen.
            HighlightSegmenter.WithoutMarkers(segments, HighlightSegmenter.AllMarks.ToHashSet());
        }
    }

    private static void HideSingleMarkers()
    {
        var segments = HighlightSegmenter.Actions("*a* <b> [c] \"d\"", quotes: true);
        string Hide(params RpMark[] marks) => Show(HighlightSegmenter.WithoutMarkers(segments, marks.ToHashSet()));

        Check.Equal("Einzeln: keins", Hide(), "+*a*|- |+<b>|- |+[c]|- |+\"d\"");
        Check.Equal("Einzeln: Stern", Hide(RpMark.Star), "+a|- |+<b>|- |+[c]|- |+\"d\"");
        Check.Equal("Einzeln: spitz und Rede", Hide(RpMark.Angle, RpMark.Quote), "+*a*|- |+b|- |+[c]|- |+d");
        Check.Equal("Einzeln: eckig", Hide(RpMark.Square), "+*a*|- |+<b>|- |+c|- |+\"d\"");

        // Ein Link mitten in der Handlung teilt sie in drei Stücke.
        var linked = ChatLinks.Mark(
            HighlightSegmenter.Actions("*zeigt Schwert herum*"), [new ItemLink(7, 7, 1, false)]);
        Check.Equal("Einzeln: Link in der Handlung",
            Show(HighlightSegmenter.WithoutMarkers(linked, new HashSet<RpMark> { RpMark.Star })),
            "+zeigt |+Schwert|+ herum");
    }
}
