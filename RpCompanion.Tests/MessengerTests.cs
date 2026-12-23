using System.Numerics;
using System.Reflection;
using Dalamud.Game.Text;
using Dalamud.Plugin.Services;
using RpCompanion.Models;
using RpCompanion.Services;
using RpCompanion.Windows;

namespace RpCompanion.Tests;

/// <summary>Der Messenger: wann Fenster aufgehen, wo sie liegen und was darin steht.</summary>
public static class MessengerTests
{
    public static void Run()
    {
        PopUps();
        ManyAtOnce();
        Tabs();
        TellTargets();
        Lines();
        Placement();
        Drafts();
        Aborts();
    }

    private static ChatEntry Tell(long id, string name, bool own = false) =>
        new(id, new DateTime(2026, 12, 23), own ? XivChatType.TellOutgoing : XivChatType.TellIncoming, name, "Shiva", "Hallo")
        {
            SenderWorldId = 67,
            IsOwn = own,
        };

    private static void PopUps()
    {
        var list = new ConversationList();
        List<ChatEntry> entries = [Tell(1, "Aria Wind")];
        list.Update(entries);
        list.PopUp(busy: false);
        Check.True("Messenger: ausgeschaltet geht nichts auf", !list.Open[0].WindowOpen);

        entries.Add(Tell(2, "Bo Stone"));
        list.Update(entries, messenger: true);
        list.PopUp(busy: true);
        var bo = list.Open[1];
        Check.True("Messenger: im Kampf wartet das Fenster", !bo.WindowOpen && bo.Waiting);
        list.PopUp(busy: false);
        Check.True("Messenger: danach geht es auf", bo.WindowOpen && !bo.Waiting);
        Check.True("Messenger: von selbst ohne Fokus", !bo.TakeFocus());
        Check.True("Messenger: das frühere Gespräch bleibt zu", !list.Open[0].WindowOpen);
        Check.Equal("Messenger: Welt für die Aktionen", bo.WorldId, 67u);

        bo.Minimize();
        entries.Add(Tell(3, "Bo Stone"));
        list.Update(entries, messenger: true);
        list.PopUp(busy: false);
        Check.True("Messenger: Zugeklapptes bleibt zu", !bo.WindowOpen);

        bo.OpenWindow(focus: true);
        Check.True("Messenger: auf Wunsch mit Fokus", bo.TakeFocus());
        Check.True("Messenger: aber nur einmal", !bo.TakeFocus());

        // Wer im Kampf selbst zuklappt, will das Fenster auch danach nicht.
        entries.Add(Tell(4, "Kim Lee"));
        list.Update(entries, messenger: true);
        list.PopUp(busy: true);
        list.Open[2].Minimize();
        list.PopUp(busy: false);
        Check.True("Messenger: im Kampf zugeklappt", !list.Open[2].WindowOpen);

        list.Close(bo);
        entries.Add(Tell(5, "Bo Stone", own: true));
        list.Update(entries, messenger: true);
        list.PopUp(busy: false);
        Check.True("Messenger: nach dem Schließen öffnet Neues wieder", list.Open.Any(c => c.Name == "Bo Stone" && c.WindowOpen));
    }

    private static void ManyAtOnce()
    {
        var list = new ConversationList();
        var entries = Enumerable.Range(0, 12).Select(i => Tell(i + 1, $"Gast {(char)('A' + i)}")).ToList();
        list.Update(entries, messenger: true);
        list.PopUp(busy: false);
        Check.Equal("Messenger: nicht zu viele auf einmal", list.Open.Count(c => c.WindowOpen), ConversationList.MaxPopUps);
        Check.Equal("Messenger: alle in der Liste", list.Open.Count, 12);

        // Der Rest springt auch später nicht nach, wenn man Fenster zuklappt.
        list.Open[0].Minimize();
        list.PopUp(busy: false);
        Check.Equal("Messenger: nichts rückt nach", list.Open.Count(c => c.WindowOpen), ConversationList.MaxPopUps - 1);
    }

    private static void Tabs()
    {
        var configuration = new Configuration();
        configuration.EnsureTabs();
        Check.True("Messenger: anfangs aus", !configuration.Messenger);

        var rest = ChatTab.WithoutTells(configuration.Tabs);
        Check.Equal("Messenger: nur der Flüster-Tab fällt weg", rest.Count, configuration.Tabs.Count - 1);
        Check.True("Messenger: der richtige", rest.All(tab => tab.Preset != TabPreset.Tell));

        ChatTab onlyTells = new() { Channels = [ChatChannelKind.Tell] };
        ChatTab mixed = new() { Channels = [ChatChannelKind.Tell, ChatChannelKind.Party] };
        ChatTab empty = new();
        Check.Equal("Messenger: ein einziger Flüster-Tab bleibt", ChatTab.WithoutTells([onlyTells]).Count, 1);
        Check.True("Messenger: gemischte und leere Tabs bleiben",
            ChatTab.WithoutTells([onlyTells, mixed, empty]).SequenceEqual([mixed, empty]));
    }

    private static void TellTargets()
    {
        Check.Equal("Empfänger: mit Welt", SendChannels.TellTarget("/tell Aria Wind@Shiva "), ("Aria Wind", "Shiva"));
        Check.Equal("Empfänger: ohne Welt", SendChannels.TellTarget("/tell Aria Wind"), ("Aria Wind", null));
        foreach (var text in new[]
        {
            "", "Hallo", "/tell ", "/tell Aria", "/tell Aria Wind@", "/tell Aria Wind@Shiva Hallo", "/tell Aria Wind hallo",
            "/tell <t> ", "/tell a@b@c d", "/tellx Aria Wind",
        })
        {
            Check.True($"Empfänger: keiner in '{text}'", SendChannels.TellTarget(text) is null);
        }
    }

    private static void Lines()
    {
        Check.Equal("Gespräch: Vornamen", Conversation.Speakers("Aria Wind", "Bo Stone", shorten: true), ("Aria", "Bo"));
        Check.Equal("Gespräch: gleiche Vornamen", Conversation.Speakers("Aria Wind", "Aria Stein", shorten: true), ("Aria Wind", "Aria Stein"));
        Check.Equal("Gespräch: Deckname bleibt ganz", Conversation.Speakers("Aria Wind", "Person A", shorten: false), ("Aria", "Person A"));

        var link = new UrlLink(5, 11, "https://example.org");
        var theirs = Tell(1, "Bo Stone") with { Text = "Sieh example.org", Links = [link] };
        var line = ChatLine.Dialog(theirs, "Bo");
        var links = ChatLinks.ForLine(theirs, line, "Bo");
        Check.Equal("Gespräch: Zeile", line, "Bo: Sieh example.org");
        Check.True("Gespräch: Name führt zur Person",
            links[0] is PlayerLink { Name: "Bo Stone", World: "Shiva", Start: 0, Length: 2 });
        Check.Equal("Gespräch: Adresse an der richtigen Stelle", line.Substring(links[1].Start, links[1].Length), "example.org");

        // Vor eigenen Nachrichten steht man selbst, nicht der Empfänger.
        var mine = theirs with { Type = XivChatType.TellOutgoing };
        Check.True("Gespräch: eigener Name ist kein Link",
            ChatLinks.ForLine(mine, ChatLine.Dialog(mine, "Aria"), "Aria") is [UrlLink { Start: 11 }]);
    }

    private static void Placement()
    {
        ScreenArea screen = new(new Vector2(100, 50), new Vector2(1920, 1080));
        foreach (var scale in new[] { 1f, 1.5f })
        {
            var size = new Vector2(400, 290) * scale;
            foreach (var at in new[] { new Vector2(110, 640), new Vector2(110, 60), new Vector2(1500, 640), new Vector2(110, 1000) })
            {
                ScreenArea chat = new(at, new Vector2(480, 420));
                var places = Enumerable.Range(0, 12).Select(i => WhisperPlacement.Start(i, size, screen, chat, scale)).ToList();
                foreach (var place in places)
                {
                    Check.True($"Platz: im Bild ({at}, {scale})",
                        place.X >= 100 && place.Y >= 50 && place.X + size.X <= 2020 && place.Y + size.Y <= 1130);
                }

                Check.True($"Platz: nicht über dem Chat ({at}, {scale})", !Overlap(places[0], size, chat.Position, chat.Size));
                Check.True($"Platz: die ersten vier verdecken sich nicht ({at}, {scale})",
                    !(from a in Enumerable.Range(0, 4) from b in Enumerable.Range(0, a) select Overlap(places[a], size, places[b], size)).Any(x => x));
                Check.Equal($"Platz: keiner doppelt ({at}, {scale})", places.Distinct().Count(), places.Count);
            }
        }

        // Kein Platz neben dem Chat: wenigstens im Bild.
        var full = WhisperPlacement.Start(0, new Vector2(400, 290), screen, screen, 1f);
        Check.True("Platz: Chat füllt den Bildschirm", full.X >= 100 && full.X + 400 <= 2020 && full.Y >= 50 && full.Y + 290 <= 1130);
    }

    private static bool Overlap(Vector2 a, Vector2 sizeA, Vector2 b, Vector2 sizeB) =>
        a.X < b.X + sizeB.X && b.X < a.X + sizeA.X && a.Y < b.Y + sizeB.Y && b.Y < a.Y + sizeA.Y;

    private static void Drafts()
    {
        var (chat, window, _) = Bars();
        var bo = new Conversation("Bo Stone", "Odin", 0);
        ChatTab say = new();

        chat.Select(say);
        chat.Draft = "laut";
        chat.Select(bo.Tab);
        chat.Draft = "leise";
        chat.HandOver(bo.Tab, window);
        window.Select(bo.Tab);
        Check.Equal("Umzug: Entwurf im Fenster", window.Draft, "leise");
        Check.Equal("Umzug: nicht mehr im Chat", chat.Draft, "");

        chat.Select(say);
        Check.Equal("Umzug: der andere Entwurf bleibt", chat.Draft, "laut");

        // Die Vorschau darf verborgene Namen nicht verraten.
        Check.Equal("Vorschau: ohne den Empfänger", window.ShownDraft(bo.Tab), "leise");
        Check.Equal("Vorschau: mit festem Kanal", chat.ShownDraft(new ChatTab { SendCommand = "/em" }), "/em laut");

        // Wird die Welt erst im Fenster bekannt, geht der Text trotzdem nicht verloren.
        var kim = new Conversation("Kim Lee", null, 0);
        window.Select(kim.Tab);
        window.Draft = "an Kim";
        kim.LearnWorld("Shiva");
        window.HandOver(kim.Tab, chat);
        chat.Select(kim.Tab);
        Check.Equal("Umzug: auch mit neuer Welt", chat.Draft, "an Kim");
    }

    private static void Aborts()
    {
        var (chat, window, sender) = Bars();
        var pending = typeof(ChatSender).GetField("pendingAbort", BindingFlags.Instance | BindingFlags.NonPublic)!;

        pending.SetValue(sender, new SendAbort("Grund", "Rest", window));
        Check.True("Abbruch: nicht für den Chat", sender.TakeAbort(chat) is null);
        Check.True("Abbruch: zieht mit um", sender.Reassign(window, chat) && sender.TakeAbort(window) is null);
        Check.Equal("Abbruch: kommt einmal an", sender.TakeAbort(chat)?.Unsent, "Rest");
        Check.True("Abbruch: danach ist er weg", sender.TakeAbort(chat) is null && !sender.Reassign(chat, window));
    }

    private static (ChatInputBar Chat, ChatInputBar Window, ChatSender Sender) Bars()
    {
        var sender = new ChatSender(
            DispatchProxy.Create<IFramework, Silent>(), DispatchProxy.Create<IClientState, Silent>(),
            DispatchProxy.Create<IPluginLog, Silent>(), () => PhraseBook.Empty, () => default, () => 1f);
        var history = new InputHistory();
        ChatInputBar Bar() => new(sender, () => { }, CompletionTests.Create(), history);
        return (Bar(), Bar(), sender);
    }

    /// <summary>Ein Dienst des Spiels, der nichts tut.</summary>
    public class Silent : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.ReturnType.IsValueType && method.ReturnType != typeof(void)
                ? Activator.CreateInstance(method.ReturnType)
                : null;
    }
}
