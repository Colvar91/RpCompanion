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
    private static readonly Vector2 SmallestSize = new(320, 200);

    private readonly ChatLogService chatLog;
    private readonly Configuration configuration;
    private readonly Action saveConfiguration;
    private readonly SettingsWindow settings;
    private readonly ChatInputBar inputBar;
    private readonly ChatFonts fonts;
    private readonly HistoryPane history;
    private readonly NameMask mask;
    private readonly ChatRangeControls range;
    private readonly ConversationList conversations = new();

    // Spiel-Look: Griff oben rechts und was er zuletzt verlangt hat.
    private readonly GameChrome.CornerGrip grip = new();
    private (Vector2 Position, Vector2 Size)? resize;

    private readonly Func<bool> isLoggedIn;
    private readonly Func<bool> isInCutscene;
    private readonly Func<bool> isBusy;
    private readonly ChatScreenAreas areas;

    private readonly Dictionary<Guid, HistoryState> tabStates = [];
    private Guid activeTabId;
    private Guid menuTabId;
    private Guid lastRegularTabId;

    // Aus dem Spiel gewünschtes Gespräch, wird beim nächsten Zeichnen geöffnet.
    private (string Name, string? World)? requestedWhisper;

    // Ob Geflüstertes im vorigen Bild im Messenger stand.
    private bool messenger;

    // Die Reichweite, im Optionsmenü gewählt und im selben Bild noch außerhalb davon geöffnet.
    private bool rangeRequested;

    private long lastDrawTick;
    private long lastTypingTick;

    public ChatWindow(
        ChatLogService chatLog,
        Configuration configuration,
        Action saveConfiguration,
        SettingsWindow settings,
        ChatFonts fonts,
        WindowTitleFont titleFont,
        HistoryPane history,
        ChatInputBar inputBar,
        NameMask mask,
        InputCompletion editorCompletion,
        Func<bool> isLoggedIn,
        Func<bool> isInCutscene,
        Func<bool> isBusy,
        ChatScreenAreas areas,
        ChatRangeControls range)
        // Der Teil nach ### ist die stabile ImGui-ID, der Titel davor darf sich ändern.
        : base("RP Chat###RpCompanionChat")
    {
        this.chatLog = chatLog;
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.settings = settings;
        this.fonts = fonts;
        this.history = history;
        this.inputBar = inputBar;
        this.mask = mask;
        this.isLoggedIn = isLoggedIn;
        this.isInCutscene = isInCutscene;
        this.isBusy = isBusy;
        this.areas = areas;
        this.range = range;
        history.Whisper = player => OpenWhisper(player.Name, player.World);
        history.Overlay = DrawGrip;
        Editor = new EditorWindow(
            inputBar, () => configuration.UseWritingWindow, DrawConditions, areas,
            editorCompletion, fonts, titleFont, configuration.ChatLook);
        history.WritesElsewhere = () => Editor.IsFocused;

        Size = new Vector2(520, 360);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = SmallestSize,
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        // Escape soll den Chat nicht schließen.
        RespectCloseHotkey = false;
    }

    /// <summary>Das Schreibfenster; muss mit angemeldet werden.</summary>
    public EditorWindow Editor { get; }

    /// <summary>Lage und Größe beim letzten Zeichnen, damit der Snooper anschließen kann.</summary>
    public Vector2 DrawnPosition { get; private set; }

    public Vector2 DrawnSize { get; private set; }

    /// <summary>Ob der Snooper offen ist und wie er umgeschaltet wird; setzt das Plugin.</summary>
    public Func<bool> SnooperOpen { get; set; } = () => false;

    public Action ToggleSnooper { get; set; } = () => { };

    /// <summary>Was der Neulings-Knopf des Spiels für diesen Charakter tut.</summary>
    public Func<NoviceButton> NoviceButton { get; set; } = () => Models.NoviceButton.None;

    public Action ClickNoviceButton { get; set; } = () => { };

    /// <summary>Die Flüstergespräche; ihre Fenster öffnet <see cref="WhisperWindows"/>.</summary>
    public ConversationList Conversations => conversations;

    /// <summary>Hier warten Entwürfe von Gesprächen, die gerade kein Fenster haben.</summary>
    public ChatInputBar Input => inputBar;

    /// <summary>Die Eingabe des Flüsterfensters, in dem man gerade ist; setzt das Plugin.</summary>
    public Func<ChatInputBar?> FocusedWhisper { get; set; } = () => null;

    /// <summary>Die Eingabe des Fensters mit diesem Gespräch, falls es zu sehen ist; setzt das Plugin.</summary>
    public Func<Conversation, ChatInputBar?> WhisperInput { get; set; } = _ => null;

    /// <summary>Das Gespräch, in dessen Fenster man zuletzt war; null, sobald man wieder im Chat ist.</summary>
    public Conversation? LastWhisper { get; set; }

    public bool WantsToReplaceNativeChat => IsOpen;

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

    public void FocusInput() => (FocusedWhisper() ?? inputBar).Focus();

    /// <summary>Beim Ausloggen: Eingaben und Gespräche vergessen.</summary>
    public void ResetSession()
    {
        inputBar.Reset();
        conversations.Clear();
        mask.Clear();
        requestedWhisper = null;
        LastWhisper = null;
        Editor.IsOpen = false;
    }

    /// <summary>Ergänzt, was von Tabs und Gesprächen ein Update des Plugins überdauern soll.</summary>
    public SessionSnapshot Keep(SessionSnapshot session)
    {
        var open = conversations.Open;
        var active = open.ToList().FindIndex(conversation => conversation.Tab.Id == activeTabId);
        return session with
        {
            Conversations = [.. open.Select(conversation => new KeptConversation(
                conversation.Name, conversation.World, conversation.WorldId, SeenIn(conversation),
                conversation.WindowOpen, conversation.Waiting))],
            SeenInTab = configuration.Tabs.Where(tab => tabStates.ContainsKey(tab.Id))
                .ToDictionary(tab => tab.Id, tab => tabStates[tab.Id].SeenId),
            ActiveTab = lastRegularTabId,
            ActiveConversation = active < 0 ? null : active,
            Drafts = inputBar.KeepDrafts(),
        };

        // Ohne Messenger merkt sich der Tab, was gelesen ist.
        long SeenIn(Conversation conversation) =>
            !messenger && tabStates.TryGetValue(conversation.Tab.Id, out var state) ? state.SeenId : conversation.SeenId;
    }

    public void Restore(SessionSnapshot session)
    {
        // Sonst hielte das nächste Bild den Messenger für gerade eingeschaltet und klappte alles zu.
        messenger = configuration.Messenger;

        List<Conversation> kept = [.. session.Conversations.Select(conversation => new Conversation(conversation))];
        conversations.Restore(kept, session.LastId);
        foreach (var (tab, seen) in session.SeenInTab)
            tabStates[tab] = new HistoryState { SeenId = seen };

        lastRegularTabId = session.ActiveTab;
        activeTabId = session.ActiveConversation is { } active && active >= 0 && active < kept.Count
            ? kept[active].Tab.Id
            : session.ActiveTab;
        inputBar.RestoreDrafts(session.Drafts);
    }

    public bool IsShown => IsOpen && Environment.TickCount64 - lastDrawTick < 500;

    public void InsertText(string text)
    {
        if (!SendChannels.IsTell(text))
            InputFor(text).Insert(text);
        else if (configuration.Messenger && SendChannels.TellTarget(text) is { } target)
            OpenWhisper(target.Name, target.World);
        // Sonst hat den Empfänger schon der Gesprächs-Tab übernommen.
        else if (requestedWhisper is null)
            inputBar.Insert(text);
    }

    /// <summary>
    /// Zum "Verlinken" klickt man ins Spiel und verlässt damit das Flüsterfenster. Der Link gehört
    /// trotzdem dorthin, wo man zuletzt geschrieben hat; Befehle beginnen immer im Chat.
    /// </summary>
    private ChatInputBar InputFor(string text) =>
        FocusedWhisper()
        ?? (LastWhisper is { } last && !text.StartsWith('/') ? WhisperInput(last) : null)
        ?? inputBar;

    /// <summary>"Flüstern" wurde in einem Menü des Spiels gewählt.</summary>
    public void RequestWhisper(string name, string? world)
    {
        if (WantsToReplaceNativeChat)
            OpenWhisper(name, world);
    }

    /// <summary>Öffnet das Gespräch beim nächsten Zeichnen, etwa aus dem Snooper.</summary>
    public void OpenWhisper(string name, string? world) =>
        requestedWhisper = (name, world is { Length: > 0 } ? world : null);

    // Ohne Chatfenster gäbe es weder Rückmeldung zum Senden noch Tabs.
    public override void OnClose() => Editor.IsOpen = false;

    // Nur das Zeichnen entfällt; das Fenster bleibt offen und ist danach wieder da.
    // Im Titelmenü und in der Charakterauswahl gibt es keinen Chat.
    public override bool DrawConditions() =>
        isLoggedIn() && !isInCutscene();

    protected override Look Look => configuration.ChatLook();

    public override void PreDraw()
    {
        // Ohne Titelleiste sitzen die Tabs ganz oben (im Spiel-Look ganz unten); verschoben
        // wird das Fenster durch Ziehen an einer freien Stelle, geschlossen über das Optionsmenü.
        Flags = ImGuiWindowFlags.NoTitleBar;
        if (configuration.LockWindow)
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

        // Alles ist auf die Fensterhöhe abgestimmt; ein Rundungsfehler soll keinen Balken zeigen.
        // Größer gezogen wird im Spiel-Look wie dort nur am Griff oben rechts.
        if (configuration.GameLook)
            Flags |= ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoResize;

        // Am Griff gezogen: Lage und Größe für dieses Bild vorgeben, sonst bleibt alles frei.
        if (resize is { } wanted)
        {
            Position = wanted.Position;
            PositionCondition = ImGuiCond.Always;
            Size = wanted.Size / ImGuiHelpers.GlobalScale;
            SizeCondition = ImGuiCond.Always;
            resize = null;
        }
        else
        {
            Position = null;
            SizeCondition = ImGuiCond.FirstUseEver;
        }

        // Im Spiel-Look zeichnet Draw den Hintergrund selbst, mit weichem Rand.
        BgAlpha = configuration.GameLook ? 0 : configuration.WindowOpacity;
        base.PreDraw();
    }

    public override void Draw()
    {
        FrameTiming.Mark("Vor dem Chat");
        using var font = fonts.Push(0);
        if (Theme.GameLook)
            DrawGameBackground();

        lastDrawTick = Environment.TickCount64;
        DrawnPosition = ImGui.GetWindowPos();
        DrawnSize = ImGui.GetWindowSize();

        // Damit Tooltips des Spiels nicht über dem Chat aufgehen.
        ReportArea(areas, "chat");
        if (ImGui.GetIO().WantTextInput)
            lastTypingTick = lastDrawTick;
        if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) || Editor.IsFocused)
            LastWhisper = null;

        configuration.EnsureTabs();
        var entries = chatLog.GetEntries();
        if (messenger != configuration.Messenger)
            SwitchMessenger();

        conversations.Update(entries, messenger);
        if (messenger)
            conversations.PopUp(configuration.MessengerWaitsInCombat && isBusy());

        var tabs = messenger ? ChatTab.WithoutTells(configuration.Tabs) : configuration.Tabs;

        if (requestedWhisper is { } request)
        {
            requestedWhisper = null;
            Whisper(request.Name, request.World, entries);
        }

        if (tabs.All(tab => tab.Id != activeTabId) && TabConversation(activeTabId) is null)
            activeTabId = tabs.Any(tab => tab.Id == lastRegularTabId) ? lastRegularTabId : tabs[0].Id;

        mask.Enabled = configuration.HideNames;
        mask.Learn(entries);
        FrameTiming.Mark("Chat-Vorbereitung");

        var whispers = conversations.Open
            .Select(conversation => new WhisperTab(
                conversation.Tab.Id,
                mask.Enabled ? mask.Name(conversation.Name) : conversations.LabelFor(conversation),
                mask.Enabled ? mask.Name(conversation.Name) : conversation.FullName,
                UnreadIn(conversation, entries)))
            .ToList();

        // Im Spiel-Look stehen die Tabs wie dort ganz unten, unter der Eingabe. Gezeichnet
        // werden sie trotzdem zuerst, damit ein Klick schon in diesem Bild zählt.
        var top = ImGui.GetCursorPos();
        if (Theme.GameLook)
            ImGui.SetCursorPosY(ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - ChatTabStrip.Height);

        // Unten im Fenster, wie im Spiel: im Spiel-Look hinter dem Zahnrad, sonst neben der Eingabe.
        var novice = configuration.ShowNoviceButton ? NoviceButton() : Models.NoviceButton.None;
        inputBar.Novice = Theme.GameLook ? Models.NoviceButton.None : novice;

        var strip = ChatTabStrip.Draw(
            tabs, activeTabId, tab => UnreadIn(tab, entries), messenger ? [] : whispers, messenger ? whispers : null,
            mask.Enabled, SnooperOpen(), configuration.LimitChatRange ? ChatRange.Clamp(configuration.ChatRangeYalms) : null,
            Theme.GameLook ? novice : Models.NoviceButton.None);
        activeTabId = strip.ActiveId;
        if (Theme.GameLook)
            ImGui.SetCursorPos(top);
        FrameTiming.Mark("Tab-Leiste");

        // Tastenkürzel nur, solange hier oder im Schreibfenster gearbeitet wird.
        var step = TabStep();
        if (step != 0 && (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) || Editor.IsFocused))
            SwitchTab(step, tabs, messenger ? [] : whispers);
        if (strip.NamesToggled)
            ToggleNames();

        if (strip.SnooperToggled)
            ToggleSnooper();

        if (strip.NoviceClicked)
            ClickNoviceButton();

        ConversationOf(strip.OpenId)?.OpenWindow(focus: true);
        if (ConversationOf(strip.CloseId) is { } closed)
            Close(closed);

        if (strip.SettingsRequested)
            settings.Open(SettingsWindow.Page.Chat);

        // Außerhalb der Tab-Leiste, damit Öffnen und Zeichnen dieselbe ImGui-ID sehen.
        if (strip.MenuRequested)
        {
            menuTabId = strip.MenuTabId;
            ImGui.OpenPopup("##options");
        }

        DrawOptions();
        if (strip.RangeRequested || rangeRequested)
        {
            rangeRequested = false;
            ImGui.OpenPopup("##range");
        }

        DrawRange();

        // Erst nach dem Menü: Es kann das offene Gespräch schließen.
        var conversation = TabConversation(activeTabId);
        var activeTab = conversation?.Tab ?? tabs.First(tab => tab.Id == activeTabId);
        if (conversation is null)
            lastRegularTabId = activeTabId;
        else
            conversation.StyleLike(tabs);

        inputBar.Select(activeTab);
        inputBar.ShowPreview = configuration.ShowInputPreview;
        Func<ChatEntry, bool> shows = conversation is null
            ? entry => ShowsIn(activeTab, entry)
            : conversation.Shows;
        var below = Theme.GameLook ? ChatTabStrip.Height + TabGap : 0;
        var footer = inputBar.HeightFor(activeTab, below) + below;

        var state = StateOf(activeTab, entries);
        history.Draw(activeTab, state, shows, entries, footer);
        state.SeenId = history.LatestId(entries);
        FrameTiming.Mark("Verlauf");
        inputBar.HidePreview = Editor.IsOpen;
        inputBar.UseWindow = configuration.UseWritingWindow;
        inputBar.KeepFocus = configuration.KeepInputFocus;
        if (inputBar.Draw(activeTab))
            ClickNoviceButton();

        Editor.Follow(activeTab);
        if (inputBar.TakeWindowRequest())
            Editor.Write();

        FrameTiming.Mark("Eingabe");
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

    /// <summary>Spiel-Look: Der Griff oben rechts liegt im Verlauf, sonst bekäme er die Maus nicht.</summary>
    private void DrawGrip()
    {
        if (Theme.GameLook && !configuration.LockWindow
            && grip.Draw(DrawnPosition, DrawnSize, SmallestSize * ImGuiHelpers.GlobalScale) is { } wanted)
        {
            resize = wanted;
        }
    }

    private void ToggleNames()
    {
        configuration.HideNames = !configuration.HideNames;
        saveConfiguration();
    }

    /// <summary>
    /// Meldet die Fläche des gerade gezeichneten Fensters und die Maus, wenn es im Bild des
    /// Spiels liegt. Jedes Fenster meldet die Maus selbst: Liegt eines auf einem anderen
    /// Monitor, stimmt die Position trotzdem.
    /// </summary>
    public static void ReportArea(ChatScreenAreas areas, string name)
    {
        var main = ImGui.GetMainViewport();
        if (ImGui.GetWindowViewport().ID != main.ID)
            return;

        var position = ImGui.GetWindowPos() - main.Pos;
        var size = ImGui.GetWindowSize();
        areas.Report(name, new Area(position.X, position.Y, position.X + size.X, position.Y + size.Y));
        areas.ReportCursor(ImGui.GetMousePos() - main.Pos);
    }

    private Conversation? ConversationOf(Guid tabId) =>
        conversations.Open.FirstOrDefault(conversation => conversation.Tab.Id == tabId);

    /// <summary>Das Gespräch zu diesem Tab; mit dem Messenger gibt es dafür keine Tabs.</summary>
    private Conversation? TabConversation(Guid tabId) => messenger ? null : ConversationOf(tabId);

    /// <summary>Mit dem Messenger steht Geflüstertes nur dort und nicht mehr im Chat.</summary>
    private bool ShowsIn(ChatTab tab, ChatEntry entry) =>
        tab.Shows(entry.Type)
        && !(messenger && entry.Type is XivChatType.TellIncoming or XivChatType.TellOutgoing);

    /// <summary>
    /// Der Messenger wurde ein- oder ausgeschaltet: Laufende Gespräche ziehen um und behalten,
    /// was schon gelesen ist. Nur das gerade offene bekommt gleich ein Fenster.
    /// </summary>
    private void SwitchMessenger()
    {
        messenger = configuration.Messenger;
        foreach (var conversation in conversations.Open)
        {
            if (tabStates.Remove(conversation.Tab.Id, out var state))
                conversation.SeenId = state.SeenId;

            if (messenger && conversation.Tab.Id == activeTabId)
                conversation.OpenWindow(focus: false);
            else
                conversation.Minimize();
        }
    }

    public void Close(Conversation conversation)
    {
        conversations.Close(conversation);
        inputBar.Forget(conversation.Tab);
        tabStates.Remove(conversation.Tab.Id);
        if (activeTabId == conversation.Tab.Id)
            activeTabId = lastRegularTabId;

        // Ein offenes Gespräch darf nicht ohne Tab zurückbleiben.
        if (configuration.Tabs.All(tab => tab.Id != activeTabId) && ConversationOf(activeTabId) is null)
            activeTabId = configuration.Tabs[0].Id;
    }

    private HistoryState StateOf(ChatTab tab, IReadOnlyList<ChatEntry> entries)
    {
        if (!tabStates.TryGetValue(tab.Id, out var state))
        {
            // Ein neuer Tab beginnt ohne ungelesene Nachrichten.
            state = new HistoryState { SeenId = history.LatestId(entries) };
            tabStates[tab.Id] = state;
        }

        return state;
    }

    private int UnreadIn(ChatTab tab, IReadOnlyList<ChatEntry> entries)
    {
        var state = StateOf(tab, entries);
        return tab.ShowUnread && tab.Id != activeTabId
            ? state.CountUnread(
                entries,
                (messenger ? -tab.Channels.Count : tab.Channels.Count, history.RangeFilter),
                entry => ShowsIn(tab, entry) && !entry.IsDivider && !history.Hides(entry))
            : 0;
    }

    private int UnreadIn(Conversation conversation, IReadOnlyList<ChatEntry> entries)
    {
        if (!tabStates.TryGetValue(conversation.Tab.Id, out var state))
        {
            // Anders als bei normalen Tabs zählt die Nachricht, die ihn geöffnet hat.
            state = new HistoryState { SeenId = conversation.SeenId };
            tabStates[conversation.Tab.Id] = state;
        }

        // Was im Messenger gelesen ist, merkt sich das Gespräch selbst.
        if (messenger)
            state.SeenId = conversation.SeenId;

        return conversation.Tab.Id != activeTabId
            ? state.CountUnread(
                entries, default, entry => entry.Type == XivChatType.TellIncoming && conversation.Shows(entry))
            : 0;
    }

    /// <summary>Spiel-Look: zwischen Eingabe und Tabs bleibt wie im Spiel etwas Luft.</summary>
    private static float TabGap => 6 * ImGuiHelpers.GlobalScale;

    /// <summary>
    /// Spiel-Look: Wie im Spiel liegen Eingabe und Tabs ohne Hintergrund über der Spielwelt.
    /// Er läuft oberhalb des Eingabefelds aus und endet auf halber Höhe des Kanalnamens.
    /// Eingabe und Tabs haben feste Plätze am unteren Rand, deshalb steht das schon vorher fest.
    /// </summary>
    private void DrawGameBackground()
    {
        var fieldTop = ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y
            - ChatTabStrip.Height - TabGap - ImGui.GetFrameHeightWithSpacing();
        Theme.DrawGameBackground(configuration.GameBackgroundOpacity(), fieldTop - ImGui.GetTextLineHeight() / 2);
    }

    private void Whisper(string name, string? world, IReadOnlyList<ChatEntry> entries)
    {
        var conversation = conversations.OpenWith(name, world, history.LatestId(entries));
        if (messenger)
        {
            conversation.OpenWindow(focus: true);
            return;
        }

        activeTabId = conversation.Tab.Id;
        inputBar.Focus();
    }

    private void DrawOptions()
    {
        using var spacing = Theme.PushMenuSpacing();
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
        // Geöffnet wird außerhalb dieses Menüs, sonst hinge das neue daran und schlösse mit ihm.
        if (ImGui.Selectable(L.ChatRangeMenu))
            rangeRequested = true;

        if (ImGui.Selectable(configuration.Messenger ? L.MessengerOff : L.MessengerOn))
        {
            configuration.Messenger = !configuration.Messenger;
            saveConfiguration();
        }

        if (ImGui.Selectable(configuration.HideNames ? L.ShowNames : L.HideNamesShort))
            ToggleNames();

        if (ImGui.Selectable(L.ClearChat))
        {
            chatLog.Clear();
            foreach (var open in conversations.Open.ToList())
                Close(open);
        }

        if (ImGui.Selectable(L.CloseWindow))
            IsOpen = false;
    }

    /// <summary>Kleines Fenster mit den Reglern der Reichweite; solange es offen ist, steht der Kreis.</summary>
    private void DrawRange()
    {
        using var popup = ImRaii.Popup("##range");
        if (!popup.Success)
            return;

        ImGui.TextColored(Theme.Gold, L.RangeHeading);
        ImGui.Separator();
        range.Draw();
        range.ShowCircle();
    }
}
