using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Chatfenster mit eigenen Tabs, Optionsmenü und Eingabezeile.</summary>
public sealed class ChatWindow : ThemedWindow, IChatInputHost
{
    private readonly ChatLogService chatLog;
    private readonly Configuration configuration;
    private readonly Action saveConfiguration;
    private readonly SettingsWindow settings;
    private readonly ChatInputBar inputBar;
    private readonly ChatFonts fonts;
    private readonly ItemTooltip itemTooltip;
    private readonly ChatMenu chatMenu;
    private readonly ChatActions chatActions;
    private readonly Scene scene;
    private readonly NameMask mask;
    private readonly ConversationList conversations = new();
    private readonly LineHeights lineHeights = new();
    private readonly Func<bool> isLoggedIn;
    private readonly Func<bool> isInCutscene;
    private readonly WindowOcclusion occlusion;

    private readonly Dictionary<Guid, TabState> tabStates = [];
    private Guid activeTabId;
    private Guid menuTabId;
    private Guid lastRegularTabId;

    // Aus dem Spiel gewünschtes Gespräch, wird beim nächsten Zeichnen geöffnet.
    private (string Name, string? World)? requestedWhisper;

    // Rechte Taste auf dem Verlauf gedrückt; Kameradrehen beginnt woanders.
    private bool rightPressedOnChat;

    private long lastDrawTick;
    private long lastTypingTick;

    public ChatWindow(
        ChatLogService chatLog,
        ChatSender chatSender,
        Configuration configuration,
        Action saveConfiguration,
        SettingsWindow settings,
        ChatFonts fonts,
        ItemTooltip itemTooltip,
        ChatMenu chatMenu,
        ChatActions chatActions,
        Scene scene,
        NameMask mask,
        Func<bool> isLoggedIn,
        Func<bool> isInCutscene,
        WindowOcclusion occlusion)
        // Der Teil nach ### ist die stabile ImGui-ID, der Titel davor darf sich ändern.
        : base("RP Chat###RpCompanionChat")
    {
        this.chatLog = chatLog;
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.settings = settings;
        this.fonts = fonts;
        this.itemTooltip = itemTooltip;
        this.chatMenu = chatMenu;
        this.chatActions = chatActions;
        this.scene = scene;
        this.mask = mask;
        this.isLoggedIn = isLoggedIn;
        this.isInCutscene = isInCutscene;
        this.occlusion = occlusion;
        inputBar = new ChatInputBar(chatSender, saveConfiguration) { DisplayName = mask.Name };
        Editor = new EditorWindow(inputBar, () => configuration.UseWritingWindow, () => DrawConditions(), occlusion);

        Size = new Vector2(520, 360);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 200),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        // Escape soll den Chat nicht schließen.
        RespectCloseHotkey = false;
    }

    /// <summary>Das Schreibfenster; muss mit angemeldet werden.</summary>
    public EditorWindow Editor { get; }

    public bool WantsToReplaceNativeChat => IsOpen && configuration.ReplaceNativeChat;

    public bool CanTakeEnter
    {
        get
        {
            var now = Environment.TickCount64;

            // Kürzlich gezeichnet (also nicht in Zwischensequenzen versteckt) und
            // nicht direkt nach dem Enter, mit dem gerade gesendet wurde.
            return now - lastDrawTick < 500 && now - lastTypingTick > 200;
        }
    }

    public void FocusInput() => inputBar.Focus();

    /// <summary>Beim Ausloggen: Eingaben und Gespräche vergessen.</summary>
    public void ResetSession()
    {
        inputBar.Reset();
        conversations.Clear();
        scene.Clear();
        mask.Clear();
        requestedWhisper = null;
        Editor.IsOpen = false;
    }

    public bool IsShown => IsOpen && Environment.TickCount64 - lastDrawTick < 500;

    public void InsertText(string text)
    {
        // Den Empfänger übernimmt schon der Gesprächs-Tab.
        if (requestedWhisper is null || !SendChannels.IsTell(text))
            inputBar.Insert(text);
    }

    /// <summary>"Flüstern" wurde in einem Menü des Spiels gewählt.</summary>
    public void RequestWhisper(string name, string? world)
    {
        if (WantsToReplaceNativeChat)
            requestedWhisper = (name, world is { Length: > 0 } ? world : null);
    }

    // Ohne Chatfenster gäbe es weder Rückmeldung zum Senden noch Tabs.
    public override void OnClose() => Editor.IsOpen = false;

    // Nur das Zeichnen entfällt; das Fenster bleibt offen und ist danach wieder da.
    // Im Titelmenü und in der Charakterauswahl gibt es keinen Chat.
    public override bool DrawConditions() =>
        isLoggedIn() && !isInCutscene();

    public override void PreDraw()
    {
        // Ohne Titelleiste sitzen die Tabs ganz oben; verschoben wird das Fenster
        // durch Ziehen an einer freien Stelle, geschlossen über das Optionsmenü.
        Flags = ImGuiWindowFlags.NoTitleBar;
        if (configuration.LockWindow)
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

        // Liegt ein Spielfenster davor, gehören die Mausklicks dem Spiel.
        if (occlusion.PointerOverGameWindow)
            Flags |= ImGuiWindowFlags.NoMouseInputs;

        BgAlpha = configuration.WindowOpacity;
        base.PreDraw();
    }

    public override void Draw()
    {
        lastDrawTick = Environment.TickCount64;
        if (ImGui.GetIO().WantTextInput)
            lastTypingTick = lastDrawTick;

        configuration.EnsureTabs();
        var tabs = configuration.Tabs;
        var entries = chatLog.GetEntries();
        conversations.Update(entries);

        if (requestedWhisper is { } request)
        {
            requestedWhisper = null;
            Whisper(request.Name, request.World, entries);
        }

        if (tabs.All(tab => tab.Id != activeTabId) && ConversationOf(activeTabId) is null)
            activeTabId = tabs.Any(tab => tab.Id == lastRegularTabId) ? lastRegularTabId : tabs[0].Id;

        mask.Enabled = configuration.HideNames;
        mask.Learn(entries);

        var whispers = conversations.Open
            .Select(conversation => new WhisperTab(
                conversation.Tab.Id,
                mask.Enabled ? mask.Name(conversation.Name) : conversations.LabelFor(conversation),
                mask.Enabled ? mask.Name(conversation.Name) : conversation.FullName,
                UnreadIn(conversation, entries)))
            .ToList();

        var strip = ChatTabStrip.Draw(tabs, activeTabId, tab => UnreadIn(tab, entries), whispers, scene, mask.Enabled);
        activeTabId = strip.ActiveId;

        // Tastenkürzel nur, solange hier oder im Schreibfenster gearbeitet wird.
        var step = TabStep();
        if (step != 0 && (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) || Editor.IsFocused))
            SwitchTab(step, tabs, whispers);
        if (strip.SceneToggled)
            scene.OnlyScene = !scene.OnlyScene;

        if (strip.NamesToggled)
            ToggleNames();

        if (ConversationOf(strip.CloseId) is { } closed)
            Close(closed);

        var conversation = ConversationOf(activeTabId);
        var activeTab = conversation?.Tab ?? tabs.First(tab => tab.Id == activeTabId);
        if (conversation is null)
            lastRegularTabId = activeTabId;
        else // Schriftgröße wie im Tab, der sonst das Geflüsterte zeigt.
            conversation.Tab.FontSize = tabs.FirstOrDefault(tab => tab.Preset == TabPreset.Tell)?.FontSize
                ?? tabs[0].FontSize;

        if (strip.SettingsRequested)
            settings.Open(SettingsWindow.Page.General);

        // Außerhalb der Tab-Leiste, damit Öffnen und Zeichnen dieselbe ImGui-ID sehen.
        if (strip.MenuRequested)
        {
            menuTabId = strip.MenuTabId;
            ImGui.OpenPopup("##options");
        }

        DrawOptions();
        inputBar.Select(activeTab);
        Func<ChatEntry, bool> shows = conversation is null
            ? entry => activeTab.Shows(entry.Type)
            : conversation.Shows;
        DrawMessages(activeTab, shows, entries, inputBar.HeightFor(activeTab));
        inputBar.HidePreview = Editor.IsOpen;
        inputBar.UseWindow = configuration.UseWritingWindow;
        inputBar.KeepFocus = configuration.KeepInputFocus;
        inputBar.Draw(activeTab);
        Editor.Follow(activeTab);
        if (inputBar.TakeWindowRequest())
            Editor.Write();
    }

    /// <summary>Strg+Tab vor, Strg+Umschalt+Tab zurück; ebenso Strg+Bild ab und Bild auf.</summary>
    private static int TabStep()
    {
        var io = ImGui.GetIO();
        if (!io.KeyCtrl || io.KeyAlt)
            return 0;

        if (ImGui.IsKeyPressed(ImGuiKey.Tab))
            return io.KeyShift ? -1 : 1;
        if (ImGui.IsKeyPressed(ImGuiKey.PageDown))
            return 1;
        if (ImGui.IsKeyPressed(ImGuiKey.PageUp))
            return -1;

        return 0;
    }

    /// <summary>Reihum durch die Tabs, die Flüstergespräche eingeschlossen.</summary>
    private void SwitchTab(int step, IReadOnlyList<ChatTab> tabs, IReadOnlyList<WhisperTab> whispers)
    {
        var ids = tabs.Select(tab => tab.Id).Concat(whispers.Select(whisper => whisper.Id)).ToList();
        var index = ids.IndexOf(activeTabId);
        activeTabId = ids[((index < 0 ? 0 : index) + step + ids.Count) % ids.Count];

        // Ein aktives Textfeld behält sonst seinen Text und schriebe ihn in den neuen Tab,
        // ein privater Entwurf landete womöglich im öffentlichen Kanal.
        var typing = ImGui.GetIO().WantTextInput;
        ImGuiP.ClearActiveID();

        // Wer gerade nicht schreibt, bekommt auch kein Eingabefeld oder Schreibfenster aufgedrängt.
        if (!typing)
            return;

        if (Editor.IsOpen)
            Editor.Write();
        else
            inputBar.Focus();
    }

    private void ToggleNames()
    {
        configuration.HideNames = !configuration.HideNames;
        saveConfiguration();
    }

    private Conversation? ConversationOf(Guid tabId) =>
        conversations.Open.FirstOrDefault(conversation => conversation.Tab.Id == tabId);

    private void Close(Conversation conversation)
    {
        conversations.Close(conversation);
        tabStates.Remove(conversation.Tab.Id);
        if (activeTabId == conversation.Tab.Id)
            activeTabId = lastRegularTabId;

        // Ein offenes Gespräch darf nicht ohne Tab zurückbleiben.
        if (configuration.Tabs.All(tab => tab.Id != activeTabId) && ConversationOf(activeTabId) is null)
            activeTabId = configuration.Tabs[0].Id;
    }

    private TabState StateOf(ChatTab tab, IReadOnlyList<ChatEntry> entries)
    {
        if (!tabStates.TryGetValue(tab.Id, out var state))
        {
            // Ein neuer Tab beginnt ohne ungelesene Nachrichten.
            state = new TabState { SeenId = LatestId(entries) };
            tabStates[tab.Id] = state;
        }

        return state;
    }

    private int UnreadIn(ChatTab tab, IReadOnlyList<ChatEntry> entries)
    {
        var state = StateOf(tab, entries);
        return tab.ShowUnread && tab.Id != activeTabId
            ? entries.Count(entry => entry.LastId > state.SeenId && tab.Shows(entry.Type) && !scene.Hides(entry))
            : 0;
    }

    private int UnreadIn(Conversation conversation, IReadOnlyList<ChatEntry> entries)
    {
        if (!tabStates.TryGetValue(conversation.Tab.Id, out var state))
        {
            // Anders als bei normalen Tabs zählt die Nachricht, die ihn geöffnet hat.
            state = new TabState { SeenId = conversation.SeenId };
            tabStates[conversation.Tab.Id] = state;
        }

        return conversation.Tab.Id != activeTabId
            ? entries.Count(entry => entry.LastId > state.SeenId
                && entry.Type == XivChatType.TellIncoming && conversation.Shows(entry))
            : 0;
    }

    private void DrawMessages(
        ChatTab tab,
        Func<ChatEntry, bool> shows,
        IReadOnlyList<ChatEntry> entries,
        float footerHeight)
    {
        var state = StateOf(tab, entries);
        KeepPlace(state, shows, entries);

        // Eigener Scrollbereich; negative Höhe lässt unten Platz für die Eingabe.
        using var child = ImRaii.Child($"##messages{tab.Id}", new Vector2(0, -footerHeight), true);
        if (!child.Success)
            return;

        // Wer hochgescrollt hat, soll dort bleiben, alle anderen folgen dem Ende. Nur
        // eine Bewegung nach oben löst davon: Bricht der Text neu um (Tab zum ersten Mal
        // offen, Fenstergröße geändert), wächst bloß der Verlauf unter einem.
        var scroll = ImGui.GetScrollY();
        if (scroll >= ImGui.GetScrollMaxY() - 1f)
            state.Following = true;
        else if (scroll < state.LastScroll - 1f)
            state.Following = false;

        state.LastScroll = scroll;
        state.ScrollY = state.Following ? 0 : scroll;
        state.Drawn = entries;

        // Die Schriftgröße gilt nur für den Verlauf dieses Tabs.
        using var font = fonts.Push(tab.FontSize);

        ChatLink? hoveredLink = null;
        ChatEntry? hoveredEntry = null;

        var width = ImGui.GetContentRegionAvail().X;
        var shape = new LineShape(
            width,
            ImGui.CalcTextSize("Mg 0123").X,
            ImGui.GetFontSize(),
            configuration.ShowTimestamps,
            configuration.ShowWorldNames,
            mask.Enabled);
        state.Shape = shape;

        // 0 = Umbruch am rechten Fensterrand.
        ImGui.PushTextWrapPos(0f);
        var afterRestored = false;
        foreach (var entry in entries)
        {
            if (!shows(entry) || scene.Hides(entry))
                continue;

            // Zwischen dem Verlauf der letzten Sitzung und dem, was seitdem kam.
            if (afterRestored && !entry.IsRestored)
                DrawSessionDivider(width);

            afterRestored = entry.IsRestored;

            // Außerhalb des Sichtbaren genügt es, den Platz zu belegen.
            if (lineHeights.TryGet(entry, shape, out var height) && !ImGui.IsRectVisible(new Vector2(width, height)))
            {
                ImGui.Dummy(new Vector2(width, height));
                continue;
            }

            var top = ImGui.GetCursorScreenPos().Y;
            var hit = ChatMessageRenderer.Draw(
                entry, configuration.ShowTimestamps, configuration.ShowWorldNames, ColorOf, mask);
            MarkLine(entry, top);
            lineHeights.Set(entry, shape, ImGui.GetCursorScreenPos().Y - top - ImGui.GetStyle().ItemSpacing.Y);
            if (hit.Hovered || hit.Link is not null)
            {
                hoveredEntry = entry;
                hoveredLink = hit.Link;
            }
        }

        ImGui.PopTextWrapPos();

        if (hoveredLink is ItemLink item)
            itemTooltip.Draw(item.ItemId, item.IsHq);

        if (hoveredEntry is not null)
        {
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                rightPressedOnChat = true;

            HandleClick(hoveredLink, hoveredEntry);
        }

        if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
            rightPressedOnChat = false;

        chatMenu.Draw(player => Whisper(player.Name, player.World, entries));

        if (state.Following)
            ImGui.SetScrollHereY(1f);

        state.SeenId = LatestId(entries);
    }

    /// <summary>
    /// Fallen oben alte Nachrichten weg, rückt die Ansicht mit. Vor dem Öffnen des
    /// Scrollbereichs aufrufen, sonst springt der Text für ein Bild.
    /// </summary>
    private void KeepPlace(TabState state, Func<ChatEntry, bool> shows, IReadOnlyList<ChatEntry> entries)
    {
        // Am Ende (0) folgt die Ansicht ohnehin den neuen Nachrichten.
        if (state.ScrollY <= 0 || ReferenceEquals(state.Drawn, entries))
            return;

        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var removed = ScrollAnchor.RemovedAbove(
            state.Drawn,
            entries,
            entry => shows(entry) && !scene.Hides(entry) && lineHeights.TryGet(entry, state.Shape, out var height)
                ? height + spacing
                : 0,
            state.ScrollY);

        if (removed > 0)
            ImGuiP.SetNextWindowScroll(new Vector2(-1, Math.Max(0, state.ScrollY - removed)));
    }

    private static void DrawSessionDivider(float width)
    {
        var text = L.EarlierSession;
        var size = ImGui.CalcTextSize(text);
        var start = ImGui.GetCursorScreenPos();
        var middle = start.Y + size.Y / 2;
        var left = start.X + Math.Max(0, (width - size.X) / 2);
        var gap = 8 * ImGuiHelpers.GlobalScale;
        var color = ImGui.GetColorU32(Theme.Muted);
        var draw = ImGui.GetWindowDrawList();

        draw.AddLine(new Vector2(start.X, middle), new Vector2(left - gap, middle), color);
        draw.AddLine(new Vector2(left + size.X + gap, middle), new Vector2(start.X + width, middle), color);
        draw.AddText(new Vector2(left, start.Y), color, text);
        ImGui.Dummy(new Vector2(width, size.Y));
    }

    /// <summary>Balken am linken Rand: Gold bei Ansprache, sonst für Personen der Szene.</summary>
    private void MarkLine(ChatEntry entry, float top)
    {
        var mention = entry.IsMention && configuration.HighlightMentions;
        if (!mention && !scene.IsMember(entry))
            return;

        var scale = ImGuiHelpers.GlobalScale;
        var left = ImGui.GetWindowPos().X + 2 * scale;
        var bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y;
        var color = mention ? Theme.Gold : Theme.Accent;
        var draw = ImGui.GetWindowDrawList();

        draw.AddRectFilled(new Vector2(left, top), new Vector2(left + 3 * scale, bottom), ImGui.GetColorU32(color));

        if (mention)
        {
            var right = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X;
            draw.AddRectFilled(
                new Vector2(left, top), new Vector2(right, bottom), ImGui.GetColorU32(color with { W = 0.12f }));
        }
    }

    private Vector4? ColorOf(ChatLink link) => link switch
    {
        ItemLink item => itemTooltip.ColorOf(item.ItemId, item.IsHq),
        UrlLink => new Vector4(0.55f, 0.75f, 1f, 1f),
        MapLink or PartyLink => Theme.Gold,
        // Namen behalten die Farbe ihrer Zeile.
        _ => null,
    };

    /// <summary>
    /// Rechtsklick öffnet das Menü. Linksklick zeigt Karte und Gruppensuche direkt,
    /// bei Namen, Gegenständen und Webadressen ebenfalls das Menü.
    /// </summary>
    private void HandleClick(ChatLink? link, ChatEntry entry)
    {
        if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
        {
            if (rightPressedOnChat && ImGui.GetMouseDragDelta(ImGuiMouseButton.Right).LengthSquared() == 0)
                chatMenu.Open(link, entry);

            return;
        }

        // Wer mit der Maus das Fenster verschiebt, klickt nichts an.
        if (link is null || !ImGui.IsMouseReleased(ImGuiMouseButton.Left)
            || ImGui.GetMouseDragDelta(ImGuiMouseButton.Left).LengthSquared() > 0)
        {
            return;
        }

        switch (link)
        {
            case MapLink map:
                chatActions.ShowOnMap(map);
                break;
            case PartyLink party:
                chatActions.ShowPartyListing(party);
                break;
            default:
                chatMenu.Open(link, entry);
                break;
        }
    }

    private void Whisper(string name, string? world, IReadOnlyList<ChatEntry> entries)
    {
        activeTabId = conversations.OpenWith(name, world, LatestId(entries)).Tab.Id;
        inputBar.Focus();
    }

    // Ein weiter oben stehender Block kann den neuesten Teil enthalten.
    private static long LatestId(IReadOnlyList<ChatEntry> entries) =>
        entries.Count > 0 ? entries.Max(entry => entry.LastId) : 0;

    private void DrawOptions()
    {
        using var popup = ImRaii.Popup("##options");
        if (!popup.Success)
            return;

        if (ConversationOf(menuTabId) is { } conversation && ImGui.Selectable(L.CloseConversation))
            Close(conversation);

        var menuTab = configuration.Tabs.FirstOrDefault(tab => tab.Id == menuTabId);
        if (menuTab is not null && ImGui.Selectable(L.EditTab(menuTab.DisplayName())))
            settings.OpenTab(menuTab.Id);

        if (ImGui.Selectable(L.NewTab))
            settings.AddTab(ChatTab.Empty());

        ImGui.Separator();
        if (scene.Count > 0 && ImGui.Selectable(L.EndScene))
            scene.Clear();

        if (ImGui.Selectable(configuration.HideNames ? L.ShowNames : L.HideNamesShort))
            ToggleNames();

        if (ImGui.Selectable(L.ClearChat))
        {
            chatLog.Clear();
            conversations.Clear();
        }

        if (ImGui.Selectable(L.CloseWindow))
            IsOpen = false;
    }

    /// <summary>Nicht gespeicherter Zustand je Tab.</summary>
    private sealed class TabState
    {
        /// <summary>Neueste Nachricht, als der Tab zuletzt sichtbar war.</summary>
        public long SeenId { get; set; }

        /// <summary>Die Ansicht bleibt bei der neuesten Nachricht.</summary>
        public bool Following { get; set; } = true;

        /// <summary>Scrollstand im vorigen Bild, um ein Hochscrollen zu bemerken.</summary>
        public float LastScroll { get; set; }

        /// <summary>Scrollstand beim letzten Zeichnen, 0 wenn am Ende.</summary>
        public float ScrollY { get; set; }

        /// <summary>Die damals gezeichneten Nachrichten und womit ihre Höhe gemessen wurde.</summary>
        public IReadOnlyList<ChatEntry> Drawn { get; set; } = [];

        public LineShape Shape { get; set; }
    }
}
