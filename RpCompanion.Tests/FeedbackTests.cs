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
        Case("Gehilfe", 71, ChatChannelKind.Other);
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
            [ChatChannelKind.System, ChatChannelKind.Error, ChatChannelKind.CompanyNotice]));
        Check.True("Umstellung: nur Übriges", grouped.Tabs[1].Channels.SetEquals(
            [ChatChannelKind.Other, ChatChannelKind.Loot, ChatChannelKind.Experience, ChatChannelKind.Crafting, ChatChannelKind.Npc, ChatChannelKind.Dice]));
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
