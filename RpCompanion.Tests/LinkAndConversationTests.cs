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

        var links = ItemLinks.Read(payloads);
        Check.Equal("Link lesen: Anzahl", links.Count, 1);
        Check.Equal("Link lesen: Stelle", links[0], new ItemLink(7, 4, 1234, true));
        Check.Equal(
            "Link lesen: passt zum Text",
            new SeString(payloads).TextValue.Substring(links[0].Start, links[0].Length),
            ">Hut");
        // So kommt die Nachricht aus dem Spiel: als Bytes, die neu gelesen werden.
        var parsed = SeString.Parse(new SeString(payloads).Encode());
        Check.Equal("Link lesen: aus Bytes", ItemLinks.Read(parsed.Payloads).SingleOrDefault(), links[0]);

        Check.Equal("Link lesen: ohne Link",ItemLinks.Read([new TextPayload("x")]).Count, 0);
    }

    private static void MarkLinks()
    {
        static string Show(IEnumerable<TextSegment> segments) => string.Join(
            "|", segments.Select(s => $"{s.Text}{(s.IsHighlighted ? "!" : "")}{(s.Link > 0 ? $"#{s.Link}" : "")}"));

        var segments = new[] { new TextSegment("ab ", false), new TextSegment("*cd Hut*", true), new TextSegment(" Ei", false) };
        var marked = ItemLinks.Mark(segments, [new ItemLink(7, 3, 1, false), new ItemLink(12, 2, 2, false)]);

        Check.Equal("Link markieren", Show(marked), "ab |*cd !|Hut!#1|*!| |Ei#2");
        Check.Equal(
            "Link markieren: über Farbgrenze",
            Show(ItemLinks.Mark(segments, [new ItemLink(1, 4, 1, false)])),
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
