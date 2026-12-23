using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Gegenstandslinks und Flüstergespräche.</summary>
public static class LinkAndConversationTests
{
    public static void Run()
    {
        ReadLinks();
        MarkLinks();
        MergeLinks();
        UrlsAndNames();
        WorldNames();
        Conversations();
    }

    private static void ReadLinks()
    {
        Payload[] payloads =
        [
            new TextPayload("Schau: "),
            new ItemPayload(1234, true),
            new TextPayload(">"),
            new TextPayload("Hut"),
            RawPayload.LinkTerminator,
            new TextPayload(" schön"),
        ];

        var links = ChatLinks.Read(payloads);
        Check.Equal("Link lesen: Anzahl", links.Count, 1);
        Check.Equal("Link lesen: Stelle", links[0], (ChatLink)new ItemLink(7, 4, 1234, true));
        Check.Equal(
            "Link lesen: passt zum Text",
            new SeString(payloads).TextValue.Substring(links[0].Start, links[0].Length),
            ">Hut");
        // So kommt die Nachricht aus dem Spiel: als Bytes, die neu gelesen werden.
        var parsed = SeString.Parse(new SeString(payloads).Encode());
        Check.Equal("Link lesen: aus Bytes", ChatLinks.Read(parsed.Payloads).SingleOrDefault(), links[0]);

        Check.Equal("Link lesen: ohne Link",ChatLinks.Read([new TextPayload("x")]).Count, 0);
    }

    private static void MarkLinks()
    {
        static string Show(IEnumerable<TextSegment> segments) => string.Join(
            "|", segments.Select(s => $"{s.Text}{(s.IsHighlighted ? "!" : "")}{(s.Link > 0 ? $"#{s.Link}" : "")}"));

        var segments = new[] { new TextSegment("ab ", false), new TextSegment("*cd Hut*", true), new TextSegment(" Ei", false) };
        var marked = ChatLinks.Mark(segments, [new ItemLink(7, 3, 1, false), new ItemLink(12, 2, 2, false)]);

        Check.Equal("Link markieren", Show(marked), "ab |*cd !|Hut!#1|*!| |Ei#2");
        Check.Equal(
            "Link markieren: über Farbgrenze",
            Show(ChatLinks.Mark(segments, [new ItemLink(1, 4, 1, false)])),
            "a|b #1|*c!#1|d Hut*!| Ei");

        var runs = TextLayout.Wrap(marked, 100, text => text.Length);
        Check.Equal("Link markieren: bleibt beim Umbruch", runs.Count(run => run.Link > 0), 2);
    }

    private static void MergeLinks()
    {
        var first = Tell(1, "A B", "W", new string('x', 200));
        var second = Tell(2, "A B", "W", "Hut") with { Links = [new ItemLink(0, 3, 5, false)] };

        Check.Equal("Link beim Zusammensetzen", MessageMerger.Merge(first, second).Links[0].Start, 201);
    }

    private static void UrlsAndNames()
    {
        static string Urls(string text) =>
            string.Join(" ", ChatLinks.WithUrls([], text).OfType<UrlLink>().Select(link => link.Url));

        Check.Equal("Webadresse: mit Protokoll", Urls("siehe https://a.example/x?y=1."), "https://a.example/x?y=1");
        Check.Equal("Webadresse: ohne Protokoll", Urls("mein aria.carrd.co!"), "https://aria.carrd.co");

        // Klammern gehören dazu, wenn sie in der Adresse geöffnet wurden.
        Check.Equal("Webadresse: mit Klammern", Urls("https://a.example/wiki/Aria_(Lied)"), "https://a.example/wiki/Aria_(Lied)");
        Check.Equal("Webadresse: in Klammern", Urls("(siehe https://a.example/x)."), "https://a.example/x");
        Check.Equal("Webadresse: beides", Urls("(https://a.example/Aria_(Lied))"), "https://a.example/Aria_(Lied)");
        foreach (var around in new[] { "*zeigt {0}*", "*zeigt {0}.*", "„{0}“", "“{0}”", "'{0}'", "‚{0}‘", "«{0}»", "[{0}]", "{0}…", "**{0}**" })
            Check.Equal($"Webadresse: in {around}", Urls(string.Format(around, "https://a.example/x")), "https://a.example/x");
        Check.Equal("Webadresse: mit Pfad", Urls("(discord.gg/abc)"), "https://discord.gg/abc");
        Check.Equal("Webadresse: normaler Text nicht", Urls("Ende.Anfang, z.B. 2.5 und a@b.de"), "");
        Check.Equal("Webadresse: hinter Japanisch", Urls("詳細はhttps://a.example/x見てね。"), "https://a.example/x");
        Check.Equal("Webadresse: ohne Protokoll in Japanisch", Urls("詳細はaria.carrd.coまで"), "https://aria.carrd.co");
        Check.Equal("Webadresse: japanische Satzzeichen", Urls("「https://a.example/x」、https://b.example。"), "https://a.example/x https://b.example");
        Check.Equal("Webadresse: japanischer Pfad bleibt", Urls("https://ja.example/wiki/エオルゼア_(地名) だよ"), "https://ja.example/wiki/エオルゼア_(地名)");
        Check.Equal("Webadresse: japanische Domain bleibt", Urls("https://例え.example/テスト"), "https://例え.example/テスト");
        Check.Equal("Webadresse: Umlaute bleiben", Urls("https://müller.example/straße"), "https://müller.example/straße");
        Check.Equal(
            "Webadresse: nicht in anderen Links",
            ChatLinks.WithUrls([new ItemLink(0, 9, 1, false)], "x.com y z").Count, 1);

        var entry = new ChatEntry(1, DateTime.Now, XivChatType.Say, "Aria Wind", "Shiva", "hi aria.carrd.co")
        {
            SenderWorldId = 67,
            Links = ChatLinks.WithUrls([], "hi aria.carrd.co"),
        };
        var line = "Aria Wind (Shiva): hi aria.carrd.co";
        var onLine = ChatLinks.ForLine(entry, line);
        Check.Equal(
            "Name anklickbar",
            string.Join("|", onLine.Select(link => line.Substring(link.Start, link.Length))),
            "Aria Wind (Shiva)|aria.carrd.co");

        // Der eigene Name kommt vom Spiel ohne Welt.
        var own = entry with { SenderWorld = null, SenderWorldId = 0 };
        Check.Equal("Eigener Name anklickbar", ChatLinks.ForLine(own, "Aria Wind: hi aria.carrd.co").Count, 2);
        Check.Equal("Systemmeldung ohne Absender", ChatLinks.SenderOf(entry with { Type = XivChatType.Echo }), null);

        var runs = TextLayout.Wrap([new TextSegment("eins\n\nzwei drei", false)], 100, t => t.Length);
        Check.Equal(
            "Umbruch: Zeilenwechsel im Text",
            string.Join("|", runs.Select(run => $"{run.Line}:{run.Text}")),
            "0:eins|2:zwei drei");

        var list = new ConversationList();
        var opened = list.OpenWith("Aria Wind", "Shiva", 5);
        Check.True("Gespräch: auf Wunsch, nur einmal", ReferenceEquals(opened, list.OpenWith("Aria Wind", "Shiva", 9)));
    }

    private static void WorldNames()
    {
        // So kommt ein Spiel-Emote mit Leuten anderer Welten als reiner Text an.
        var entry = new ChatEntry(1, DateTime.Now, XivChatType.StandardEmote, "Aria Wind", "Shiva",
            "Aria WindShiva winkt Bo StoneOdin zu: <hut>")
        {
            Links =
            [
                new PlayerLink(0, 9, "Aria Wind", "Shiva", 67),
                new PlayerLink(21, 8, "Bo Stone", "Odin", 66),
                new ItemLink(38, 5, 1, false),
            ],
        };

        static string Show(ChatEntry e) =>
            string.Join("|", e.Links.Select(link => e.Text.Substring(link.Start, link.Length)));

        var shown = ChatLinks.WithWorldNames(entry, true);
        Check.Equal("Welt: lesbar angehängt", shown.Text, "Aria Wind (Shiva) winkt Bo Stone (Odin) zu: <hut>");
        Check.Equal("Welt: Links bleiben richtig", Show(shown), "Aria Wind (Shiva)|Bo Stone (Odin)|<hut>");

        var hidden = ChatLinks.WithWorldNames(entry, false);
        Check.Equal("Welt: ausgeblendet", hidden.Text, "Aria Wind winkt Bo Stone zu: <hut>");
        Check.Equal("Welt: Links ohne Welt", Show(hidden), "Aria Wind|Bo Stone|<hut>");
        Check.Equal("Welt: bleibt zum Flüstern bekannt", ((PlayerLink)hidden.Links[0]).World, "Shiva");

        var say = new ChatEntry(2, DateTime.Now, XivChatType.Say, "Aria Wind", "Shiva", "hallo") { SenderWorldId = 67 };
        var sender = (PlayerLink)ChatLinks.ForLine(say, "Aria Wind: hallo")[0];
        Check.True("Welt: Absender ohne Anzeige behält sie", sender.World == "Shiva" && sender.Length == 9);
    }

    private static void Conversations()
    {
        var list = new ConversationList();
        var entries = new List<ChatEntry>
        {
            new(1, DateTime.Now, XivChatType.Say, "C D", "W", "hallo"),
            Tell(2, "Aria Wind", "Shiva", "psst"),
        };
        list.Update(entries);

        Check.Equal("Gespräch: geht beim Flüstern auf", list.Open.Count, 1);
        var aria = list.Open[0];
        Check.Equal("Gespräch: Befehl", aria.Tab.SendCommand, "/tell Aria Wind@Shiva");
        Check.Equal("Gespräch: Kurzname", list.LabelFor(aria), "Aria");
        Check.True("Gespräch: erste Nachricht ungelesen", entries[1].LastId > aria.SeenId);
        Check.True("Gespräch: zeigt nur sich", aria.Shows(entries[1]) && !aria.Shows(entries[0]));
        Check.True("Gespräch: andere Welt ist jemand anderes", !aria.Shows(Tell(9, "Aria Wind", "Odin", "x")));

        entries.Add(Tell(3, "Aria Stein", "Odin", "hi", XivChatType.TellOutgoing));
        list.Update(entries);
        Check.Equal("Gespräch: auch beim Senden", list.Open.Count, 2);
        Check.Equal("Gespräch: gleicher Vorname", list.LabelFor(aria), "Aria Wind");

        list.Close(aria);
        list.Update(entries);
        Check.Equal("Gespräch: bleibt geschlossen", list.Open.Count, 1);

        entries.Add(Tell(4, "Aria Wind", "Shiva", "noch da?"));
        list.Update(entries);
        Check.Equal("Gespräch: geht wieder auf", list.Open.Count, 2);
        Check.True("Gespräch: Altes zählt nicht als neu", list.Open[1].SeenId >= entries[1].LastId);

        // Whisper an einen Namen mit Welt lässt sich auch lang noch aufteilen.
        var split = MessageSplitter.Split(SendChannels.Compose(new string('a', 400), aria.Tab.SendCommand));
        Check.True("Gespräch: langes Flüstern", split.Error is null && split.Parts.Count == 2
            && split.Parts.All(part => part.Message.StartsWith("/tell Aria Wind@Shiva a", StringComparison.Ordinal)));
    }

    private static ChatEntry Tell(
        long id, string name, string world, string text, XivChatType type = XivChatType.TellIncoming) =>
        new(id, DateTime.Now, type, name, world, text);
}
