using System.Numerics;
using System.Reflection;
using Dalamud.Game.Text;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;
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
        DraftsAfterClosing();
        Recall();
        SamePerson();
        Aborts();
        Notices();
        ChannelOfTheGame();
        WithoutTheCommand();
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
        Check.Equal("Gespräch: Decknamen bleiben ganz", Conversation.Speakers("Person A", "Person B", shorten: false), ("Person A", "Person B"));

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

    /// <summary>Ein neues Gespräch mit derselben Person findet, was im alten angefangen war.</summary>
    private static void DraftsAfterClosing()
    {
        ChatTab say = new();
        foreach (var (first, after) in new[] { ((string?)null, (string?)"Odin"), ("Odin", null), ("Odin", "Odin"), (null, null) })
        {
            // Mit Tabs im Chat.
            var (chat, window, _) = Bars();
            var old = new Conversation("Bo Stone", first, 0);
            chat.Select(old.Tab);
            chat.Draft = "fast fertig";
            chat.Select(say);
            chat.Forget(old.Tab);
            chat.Select(new Conversation("Bo Stone", after, 0).Tab);
            Check.Equal($"Wieder da: Tab ({first}, {after})", chat.Draft, "fast fertig");

            // Mit Fenstern im Messenger.
            (chat, window, _) = Bars();
            chat.Select(say);
            window.Select(old.Tab);
            window.Draft = "fast fertig";
            window.HandOver(old.Tab, chat);
            chat.Forget(old.Tab);
            var again = new Conversation("Bo Stone", after, 0);
            chat.HandOver(again.Tab, window);
            window.Select(again.Tab);
            Check.Equal($"Wieder da: Fenster ({first}, {after})", window.Draft, "fast fertig");
        }

        // Gleicher Name auf einer anderen Welt: Privates darf nie bei der falschen Person stehen.
        var (bar, _, _) = Bars();
        var odin = new Conversation("Bo Stone", "Odin", 0);
        bar.Select(odin.Tab);
        bar.Draft = "nur für Odin";
        bar.Select(new Conversation("Bo Stone", "Shiva", 0).Tab);
        Check.Equal("Gleicher Name: andere Welt", bar.Draft, "");
        bar.Draft = "nur für Shiva";
        bar.Select(new Conversation("Bo Stone", null, 0).Tab);
        Check.Equal("Gleicher Name: nicht eindeutig", bar.Draft, "");

        // Ein noch offenes Gespräch gibt seinen Entwurf nicht her, auch wenn seine Welt eben erst bekannt wurde.
        (bar, _, _) = Bars();
        var open = new Conversation("Bo Stone", null, 0);
        bar.Select(open.Tab);
        bar.Draft = "nur für Odin";
        open.LearnWorld("Odin");
        bar.Select(new Conversation("Bo Stone", "Shiva", 0).Tab);
        Check.Equal("Gleicher Name: offenes Gespräch behält ihn", bar.Draft, "");
        bar.Select(open.Tab);
        Check.Equal("Gleicher Name: dort ist er noch", bar.Draft, "nur für Odin");

        // Liegt an beiden Stellen Text, bleibt der sichtbare stehen und der andere im Verlauf.
        (bar, var other, _) = Bars();
        var before = new Conversation("Kim Lee", null, 0);
        bar.Select(before.Tab);
        bar.Draft = "alt";
        bar.Forget(before.Tab);
        var kim = new Conversation("Kim Lee", "Odin", 0);
        other.Select(kim.Tab);
        other.Draft = "neu";
        bar.HandOver(kim.Tab, other);
        Check.Equal("Zwei Entwürfe: der sichtbare bleibt", other.Draft, "neu");
        Check.Equal("Zwei Entwürfe: der andere im Verlauf", other.OlderEntry(), "alt");
        Check.Equal("Zwei Entwürfe: und zurück", other.NewerEntry(), "neu");
    }

    /// <summary>Pfeil hoch bringt nur den Text zurück, nie den Befehl mit dem Namen.</summary>
    private static void Recall()
    {
        var (chat, window, _) = Bars();
        var bo = new Conversation("Bo Stone", "Odin", 0);
        ChatTab say = new();
        chat.Select(say);
        chat.Draft = "laut";
        chat.Submit(say);
        window.Select(bo.Tab);
        window.Draft = "leise";
        window.Submit(bo.Tab);

        Check.Equal("Pfeil hoch: im Gespräch nur der Text", window.OlderEntry(), "leise");
        Check.Equal("Pfeil hoch: dort nichts Offenes", window.OlderEntry(), null);
        Check.Equal("Pfeil hoch: im Chat nichts Privates", chat.OlderEntry(), "laut");
        Check.Equal("Pfeil hoch: im Chat ist danach Schluss", chat.OlderEntry(), null);
        Check.Equal("Pfeil hoch: in jedem Fenster dasselbe", Same(chat, bo), "leise");

        static string? Same(ChatInputBar bar, Conversation conversation)
        {
            bar.Select(conversation.Tab);
            bar.NewerEntry();
            return bar.OlderEntry();
        }
    }

    private static void SamePerson()
    {
        foreach (var (a, b, same) in new[]
        {
            ("/tell Bo Stone", "/tell Bo Stone@Odin", true), ("/tell Bo Stone@Odin", "/tell Bo Stone@Odin", true),
            ("/tell Bo Stone@Odin", "/tell Bo Stone@Shiva", false), ("/tell Bo Stone", "/tell Bo Stein", false),
            ("", "/tell Bo Stone", false), ("/s", "/s", false),
        })
        {
            Check.Equal($"Dieselbe Person: '{a}' und '{b}'", SendChannels.IsSamePerson(a, b), same);
            Check.Equal($"Dieselbe Person: '{b}' und '{a}'", SendChannels.IsSamePerson(b, a), same);
        }
    }

    private static void ChannelOfTheGame()
    {
        static string Masked(string name) => name == "Kira Falke" ? "Person A" : name;
        foreach (var (label, tellName, expected) in new[]
        {
            ("Kira Falke", "Kira Falke", "Person A"), (">> Kira Falke", "Kira Falke", ">> Person A"),
            ("Kira FalkeOdin", "Kira Falke", "Person A"), ("Bo Stone", "Bo Stone", "Bo Stone"),
            ("Bo StoneOdin", "Bo Stone", "Bo StoneOdin"), ("Sagen", "Kira Falke", "Sagen"), ("Sagen", "", "Sagen"), ("", "", ""),
        })
        {
            Check.Equal($"Kanalname: '{label}'", SendChannels.WithDisplayName(label, tellName, Masked), expected);
        }
    }

    private static void WithoutTheCommand()
    {
        foreach (var (text, command, expected) in new[]
        {
            ("/tell Bo Stone@Odin hallo", "/tell Bo Stone@Odin", "hallo"), ("/em winkt", "/em", "winkt"),
            ("/tell Bo Stone@Odin /em winkt", "/tell Bo Stone@Odin", "/tell Bo Stone@Odin /em winkt"),
            ("/tell Bo Stone@Odinson hallo", "/tell Bo Stone@Odin", "/tell Bo Stone@Odinson hallo"),
            ("hallo", "", "hallo"), ("", "/em", ""), (" hallo", "", " hallo"),
        })
        {
            Check.Equal($"Ohne Befehl: '{text}'", SendChannels.WithoutCommand(text, command), expected);
        }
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

        // Vom Rest eines abgebrochenen Tells kommt nur der Text zurück: An wen er geht, steht schon
        // da, und der Name wäre sonst auch bei verborgenen Namen zu lesen.
        var sentFrom = typeof(ChatInputBar).GetField("sentFrom", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var kira = new Conversation("Kira Falke", "Odin", 0).Tab;
        foreach (var (unsent, expected) in new[]
        {
            ("/tell Kira Falke@Odin und der Rest", "und der Rest"),
            ("/tell Kira Falke@Odin /em steht nicht am Anfang", "/tell Kira Falke@Odin /em steht nicht am Anfang"),
            ("/em lächelt weiter", "/em lächelt weiter"),
            ("/tell Bo Stone@Odin für Bo", "/tell Bo Stone@Odin für Bo"),
        })
        {
            window.Reset();
            window.Select(kira);
            sentFrom.SetValue(window, kira.SendCommand);
            pending.SetValue(sender, new SendAbort("Grund", unsent, window));
            window.HandOver(kira, chat);
            chat.Select(kira);
            Check.Equal($"Abbruch: zurück kommt '{expected}'", chat.Draft, expected);
            chat.Reset();
        }
    }

    /// <summary>Kann ein Befehl aus einem Menü nicht raus, steht der Grund im selben Fenster.</summary>
    private static void Notices()
    {
        var (chat, window, sender) = Bars(DispatchProxy.Create<IFramework, Direct>());

        // Ein langer Text ist noch unterwegs.
        typeof(ChatSender).GetProperty(nameof(ChatSender.TotalParts))!.SetValue(sender, 3);
        sender.SendCommand("/check <t>", window);
        Check.True("Hinweis: nicht im Chat", sender.TakeNotice(chat) is null);
        Check.Equal("Hinweis: im Fenster des Menüs", sender.TakeNotice(window), L.StillSending);
        Check.True("Hinweis: nur einmal", sender.TakeNotice(window) is null);

        sender.SendCommand("/check <t>", chat);
        Check.True("Hinweis aus dem Chat: nicht im Messenger", sender.TakeNotice(window) is null);
        Check.Equal("Hinweis aus dem Chat: im Chat", sender.TakeNotice(chat), L.StillSending);

        sender.SendCommand("/check <t>", chat);
        sender.Reset();
        Check.True("Hinweis: nach dem Ausloggen weg", sender.TakeNotice(chat) is null);
    }

    private static (ChatInputBar Chat, ChatInputBar Window, ChatSender Sender) Bars(IFramework? framework = null)
    {
        var sender = new ChatSender(
            framework ?? DispatchProxy.Create<IFramework, Silent>(), DispatchProxy.Create<IClientState, Silent>(),
            DispatchProxy.Create<IPluginLog, Silent>(), () => PhraseBook.Empty, () => default, () => 1f);
        var history = new InputHistory();
        ChatInputBar Bar() => new(sender, () => { }, CompletionTests.Create(), history);
        return (Bar(), Bar(), sender);
    }

    /// <summary>Führt gleich aus, was sonst im nächsten Bild des Spiels liefe.</summary>
    public class Direct : Silent
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (args is not [Action action, ..])
                return base.Invoke(method, args);

            action();
            return Task.CompletedTask;
        }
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
