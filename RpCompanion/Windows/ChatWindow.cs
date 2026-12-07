using System.Numerics;
using Dalamud.Bindings.ImGui;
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
    private readonly Func<bool> isLoggedIn;
    private readonly Func<bool> isInCutscene;

    private readonly Dictionary<Guid, TabState> tabStates = [];
    private Guid activeTabId;
    private Guid menuTabId;

    private long lastDrawTick;
    private long lastTypingTick;

    public ChatWindow(
        ChatLogService chatLog,
        ChatSender chatSender,
        Configuration configuration,
        Action saveConfiguration,
        SettingsWindow settings,
        ChatFonts fonts,
        Func<bool> isLoggedIn,
        Func<bool> isInCutscene)
        // Der Teil nach ### ist die stabile ImGui-ID, der Titel davor darf sich ändern.
        : base("RP Chat###RpCompanionChat")
    {
        this.chatLog = chatLog;
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.settings = settings;
        this.fonts = fonts;
        this.isLoggedIn = isLoggedIn;
        this.isInCutscene = isInCutscene;
        inputBar = new ChatInputBar(chatSender, saveConfiguration);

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

    // Nur das Zeichnen entfällt; das Fenster bleibt offen und ist danach wieder da.
    // Im Titelmenü und in der Charakterauswahl gibt es keinen Chat.
    public override bool DrawConditions() =>
        isLoggedIn() && !(configuration.HideInCutscenes && isInCutscene());

    public override void PreDraw()
    {
        // Ohne Titelleiste sitzen die Tabs ganz oben; verschoben wird das Fenster
        // durch Ziehen an einer freien Stelle, geschlossen über das Optionsmenü.
        Flags = ImGuiWindowFlags.NoTitleBar;
        if (configuration.LockWindow)
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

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

        if (tabs.All(tab => tab.Id != activeTabId))
            activeTabId = tabs[0].Id;

        var strip = ChatTabStrip.Draw(tabs, activeTabId, tab => UnreadIn(tab, entries));
        activeTabId = strip.ActiveId;
        var activeTab = tabs.First(tab => tab.Id == activeTabId);

        if (strip.SettingsRequested)
            settings.Open(SettingsWindow.Page.General);

        // Außerhalb der Tab-Leiste, damit Öffnen und Zeichnen dieselbe ImGui-ID sehen.
        if (strip.MenuRequested)
        {
            menuTabId = strip.MenuTabId;
            ImGui.OpenPopup("##options");
        }

        DrawOptions();
        DrawMessages(activeTab, entries, inputBar.HeightFor(activeTab));
        inputBar.Draw(activeTab);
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
            ? entries.Count(entry => entry.LastId > state.SeenId && tab.Shows(entry.Type))
            : 0;
    }

    private void DrawMessages(ChatTab tab, IReadOnlyList<ChatEntry> entries, float footerHeight)
    {
        // Eigener Scrollbereich; negative Höhe lässt unten Platz für die Eingabe.
        using var child = ImRaii.Child($"##messages{tab.Id}", new Vector2(0, -footerHeight), true);
        if (!child.Success)
            return;

        // Vor dem Zeichnen messen: Wer hochgescrollt hat, soll dort bleiben.
        var wasAtBottom = ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 1f;
        long newest = 0;

        // Die Schriftgröße gilt nur für den Verlauf dieses Tabs.
        using var font = fonts.Push(tab.FontSize);

        // 0 = Umbruch am rechten Fensterrand.
        ImGui.PushTextWrapPos(0f);
        foreach (var entry in entries)
        {
            if (!tab.Shows(entry.Type))
                continue;

            ChatMessageRenderer.Draw(entry, configuration.ShowTimestamps);
            newest = Math.Max(newest, entry.LastId);
        }

        ImGui.PopTextWrapPos();

        var state = StateOf(tab, entries);
        if (wasAtBottom && newest != state.ScrolledId)
            ImGui.SetScrollHereY(1f);

        state.ScrolledId = newest;
        state.SeenId = LatestId(entries);
    }

    // Ein weiter oben stehender Block kann den neuesten Teil enthalten.
    private static long LatestId(IReadOnlyList<ChatEntry> entries) =>
        entries.Count > 0 ? entries.Max(entry => entry.LastId) : 0;

    private void DrawOptions()
    {
        using var popup = ImRaii.Popup("##options");
        if (!popup.Success)
            return;

        var menuTab = configuration.Tabs.FirstOrDefault(tab => tab.Id == menuTabId);
        if (menuTab is not null && ImGui.Selectable(L.EditTab(menuTab.DisplayName())))
            settings.OpenTab(menuTab.Id);

        if (ImGui.Selectable(L.NewTab))
            settings.AddTab(ChatTab.Empty());

        ImGui.Separator();
        if (ImGui.Selectable(L.ClearChat))
            chatLog.Clear();

        if (ImGui.Selectable(L.CloseWindow))
            IsOpen = false;
    }

    /// <summary>Nicht gespeicherter Zustand je Tab.</summary>
    private sealed class TabState
    {
        /// <summary>Neueste Nachricht, als der Tab zuletzt sichtbar war.</summary>
        public long SeenId { get; set; }

        /// <summary>Neueste im Tab gezeigte Nachricht, für das automatische Scrollen.</summary>
        public long ScrolledId { get; set; }
    }
}
