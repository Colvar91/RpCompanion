using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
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
    private readonly ProfileStore profiles;
    private readonly CharacterService characters;
    private readonly ProfileEditorWindow profileEditor;
    private readonly TargetCardWindow targetCard;

    private readonly Dictionary<Guid, TabState> tabStates = [];
    private Guid activeTabId;
    private Guid? menuTabId;

    // Wechselt, wenn Tabs hinzukommen, wegfallen oder umsortiert werden.
    private int tabOrder;
    private Guid? tabToSelect;

    private long lastDrawTick;
    private long lastTypingTick;

    public ChatWindow(
        ChatLogService chatLog,
        ChatSender chatSender,
        Configuration configuration,
        Action saveConfiguration,
        SettingsWindow settings,
        ProfileStore profiles,
        CharacterService characters,
        ProfileEditorWindow profileEditor,
        TargetCardWindow targetCard,
        ChatFonts fonts)
        // Der Teil nach ### ist die stabile ImGui-ID, der Titel davor darf sich ändern.
        : base("RP Chat###RpCompanionChat")
    {
        this.chatLog = chatLog;
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.settings = settings;
        this.profiles = profiles;
        this.characters = characters;
        this.profileEditor = profileEditor;
        this.targetCard = targetCard;
        this.fonts = fonts;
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
        var shownTab = configuration.Tabs.FirstOrDefault(tab => tab.Id == activeTabId) ?? configuration.Tabs[0];
        var activeTab = DrawTabs(inputBar.HeightFor(shownTab), out var openOptions);

        // Außerhalb der Tab-Leiste, damit Öffnen und Zeichnen dieselbe ImGui-ID sehen.
        if (openOptions)
            ImGui.OpenPopup("##options");
        DrawOptions();
        DrawStatusMenu();

        inputBar.Draw(activeTab);
    }

    private ChatTab DrawTabs(float footerHeight, out bool openOptions)
    {
        openOptions = false;
        var tabs = configuration.Tabs;
        var entries = chatLog.GetEntries();

        // ImGui merkt sich die Reihenfolge je Tab-Leiste. Nach Änderungen deshalb
        // eine neue Leiste beginnen und den bisherigen Tab wieder auswählen.
        var order = tabs.Aggregate(17, (hash, tab) => HashCode.Combine(hash, tab.Id));
        if (order != tabOrder)
        {
            tabOrder = order;
            tabToSelect = tabs.Any(tab => tab.Id == activeTabId) ? activeTabId : null;
        }

        using (var tabBar = ImRaii.TabBar($"##chatTabs{tabOrder}", ImGuiTabBarFlags.FittingPolicyScroll))
        {
            if (tabBar.Success)
            {
                DrawStatusButton();

                // Rechts angeheftetes Zahnrad; zusätzlich öffnet Rechtsklick auf einen Tab das Menü.
                using (ImRaii.PushFont(UiBuilder.IconFont))
                {
                    if (ImGui.TabItemButton($"{FontAwesomeIcon.Cog.ToIconString()}###options", ImGuiTabItemFlags.Trailing))
                    {
                        openOptions = true;
                        menuTabId = activeTabId;
                    }
                }

                foreach (var tab in tabs)
                {
                    var flags = tab.Id == tabToSelect ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
                    var label = TabLabel(tab, entries, out var unread);

                    // Gold nur für die Beschriftung, nicht für den Inhalt des Tabs.
                    var highlight = ImRaii.PushColor(ImGuiCol.Text, Theme.Gold, unread > 0);
                    using var item = ImRaii.TabItem(label, flags);
                    highlight.Dispose();

                    if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
                    {
                        openOptions = true;
                        menuTabId = tab.Id;
                    }

                    if (!item.Success)
                        continue;

                    // Während der Wiederauswahl meldet ImGui kurz den ersten Tab.
                    if (tabToSelect is null || tabToSelect == tab.Id)
                    {
                        activeTabId = tab.Id;
                        tabToSelect = null;
                    }

                    DrawMessages(tab, entries, footerHeight);
                }
            }
        }

        return tabs.FirstOrDefault(tab => tab.Id == activeTabId) ?? tabs[0];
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

    private string TabLabel(ChatTab tab, IReadOnlyList<ChatEntry> entries, out int unread)
    {
        var state = StateOf(tab, entries);
        unread = tab.ShowUnread && tab.Id != activeTabId
            ? entries.Count(entry => entry.LastId > state.SeenId && tab.Shows(entry.Type))
            : 0;

        var name = string.IsNullOrWhiteSpace(tab.Name) ? "Tab" : tab.Name;

        // ### hält die ImGui-ID stabil, obwohl sich Name und Zähler ändern.
        return unread > 0 ? $"{name} ({unread})###{tab.Id}" : $"{name}###{tab.Id}";
    }

    private void DrawMessages(ChatTab tab, IReadOnlyList<ChatEntry> entries, float footerHeight)
    {
        // Eigener Scrollbereich; negative Höhe lässt unten Platz für die Eingabe.
        using var child = ImRaii.Child("##messages", new Vector2(0, -footerHeight), true);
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

            ChatMessageRenderer.Draw(entry, configuration.ShowTimestamps, RpNameFor(entry));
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

    // Merker, weil das Menü außerhalb der Tab-Leiste geöffnet werden muss.
    private bool openStatusMenu;

    /// <summary>Zeigt IC/OOC des aktiven Profils; ohne Profil führt der Knopf zum Editor.</summary>
    private void DrawStatusButton()
    {
        var profile = profiles.ActiveFor(characters.Own);
        if (profile is null)
        {
            if (ImGui.TabItemButton("Profil###rpstatus", ImGuiTabItemFlags.Trailing))
                profileEditor.IsOpen = true;

            return;
        }

        using var color = ImRaii.PushColor(ImGuiCol.Text, ProfileUi.StatusColor(profile.Status));
        if (ImGui.TabItemButton($"{ProfileUi.StatusShort(profile.Status)}###rpstatus", ImGuiTabItemFlags.Trailing))
            openStatusMenu = true;
    }

    private void DrawStatusMenu()
    {
        if (openStatusMenu)
        {
            ImGui.OpenPopup("##status");
            openStatusMenu = false;
        }

        using var popup = ImRaii.Popup("##status");
        if (!popup.Success || profiles.ActiveFor(characters.Own) is not { } profile)
            return;

        foreach (var status in Enum.GetValues<RpStatus>())
        {
            if (ImGui.Selectable(ProfileUi.StatusLabel(status), status == profile.Status))
            {
                profile.Status = status;
                profiles.Touch(profile);
            }
        }

        ImGui.Separator();
        if (ImGui.Selectable("Profil bearbeiten"))
            profileEditor.IsOpen = true;
    }

    /// <summary>
    /// RP-Name des Absenders. Vorerst nur für den eigenen Charakter, die Profile
    /// anderer kommen mit dem Netzwerk-Sync.
    /// </summary>
    private string? RpNameFor(ChatEntry entry)
    {
        if (!configuration.ShowRpNames || characters.Own is not { } own)
            return null;

        if (!own.Matches(entry.SenderName, entry.SenderWorld))
            return null;

        var name = profiles.ActiveFor(own)?.DisplayName;
        return string.IsNullOrEmpty(name) ? null : name;
    }

    private void DrawOptions()
    {
        using var popup = ImRaii.Popup("##options");
        if (!popup.Success)
            return;

        var menuTab = configuration.Tabs.FirstOrDefault(tab => tab.Id == menuTabId);
        if (menuTab is not null && ImGui.Selectable($"Tab \"{menuTab.Name}\" bearbeiten"))
            settings.OpenTab(menuTab.Id);

        if (ImGui.Selectable("Neuer Tab"))
            settings.AddTab(ChatTab.Empty());

        ImGui.Separator();
        if (ImGui.Selectable("Einstellungen (/rpconfig)"))
            settings.Open(SettingsWindow.Page.General);

        if (ImGui.Selectable("RP-Profile (/rpprofil)"))
            profileEditor.IsOpen = true;

        using (ImRaii.Disabled(characters.Target is null))
        {
            if (ImGui.Selectable("Notiz zum Ziel (/rpziel)"))
                targetCard.ShowForTarget();
        }

        ImGui.Separator();
        if (ImGui.Selectable("Chat leeren"))
            chatLog.Clear();

        if (ImGui.Selectable("Fenster schließen (/rpchat)"))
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
