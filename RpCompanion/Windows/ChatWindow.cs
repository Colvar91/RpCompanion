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
    private readonly MessageClicks clicks;
    private readonly Scene scene;
    private readonly NameMask mask;
    private readonly ChatRangeControls range;
    private readonly ConversationList conversations = new();
    private readonly LineHeights lineHeights = new();

    // Spiel-Look: Bildlaufleiste links, Griff oben rechts und was er zuletzt verlangt hat.
    private readonly GameChrome.Scrollbar scrollbar = new();
    private readonly GameChrome.CornerGrip grip = new();
    private (Vector2 Position, Vector2 Size)? resize;

    // So viele unsichtbare Nachrichten werden je Bild höchstens neu gemessen. Sonst misst
    // etwa beim Ziehen am Fensterrand jedes Bild den ganzen Verlauf (bei 1000 rund 30 ms).
    private const int MeasuresPerFrame = 100;
    private readonly Func<bool> isLoggedIn;
    private readonly Func<bool> isInCutscene;
    private readonly ChatScreenAreas areas;

    private readonly Dictionary<Guid, TabState> tabStates = [];
    private Guid activeTabId;
    private Guid menuTabId;
    private Guid lastRegularTabId;

    // Aus dem Spiel gewünschtes Gespräch, wird beim nächsten Zeichnen geöffnet.
    private (string Name, string? World)? requestedWhisper;

    // Die neueste Nummer zur zuletzt gesehenen Liste; sie ändert sich nur mit einer neuen Liste.
    private (IReadOnlyList<ChatEntry>? Entries, long Id) latest;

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
        CompletionData completionData,
        Func<bool> isLoggedIn,
        Func<bool> isInCutscene,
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
        this.itemTooltip = itemTooltip;
        clicks = new MessageClicks(chatMenu, chatActions);
        this.scene = scene;
        this.mask = mask;
        this.isLoggedIn = isLoggedIn;
        this.isInCutscene = isInCutscene;
        this.areas = areas;
        this.range = range;
        var showCommands = () => configuration.ShowCommandHelp;
        inputBar = new ChatInputBar(chatSender, saveConfiguration, completionData.CreateCompletion(showCommands))
        {
            DisplayName = mask.Name,
        };
        Editor = new EditorWindow(
            inputBar, () => configuration.UseWritingWindow, () => DrawConditions(), areas,
            completionData.CreateCompletion(showCommands), fonts)
        {
            CompactLook = () => configuration.CompactLook,
        };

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

    /// <summary>Lage und Größe beim letzten Zeichnen, damit der Snooper anschließen kann.</summary>
    public Vector2 DrawnPosition { get; private set; }

    public Vector2 DrawnSize { get; private set; }

    /// <summary>Ob der Snooper offen ist und wie er umgeschaltet wird; setzt das Plugin.</summary>
    public Func<bool> SnooperOpen { get; set; } = () => false;

    public Action ToggleSnooper { get; set; } = () => { };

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
        ChatMessageRenderer.HiddenMarkers = configuration.HiddenMarkers;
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

        var strip = ChatTabStrip.Draw(
            tabs, activeTabId, tab => UnreadIn(tab, entries), whispers, scene, mask.Enabled, SnooperOpen(),
            configuration.LimitChatRange ? ChatRange.Clamp(configuration.ChatRangeYalms) : null);
        activeTabId = strip.ActiveId;
        if (Theme.GameLook)
            ImGui.SetCursorPos(top);
        FrameTiming.Mark("Tab-Leiste");

        // Tastenkürzel nur, solange hier oder im Schreibfenster gearbeitet wird.
        var step = TabStep();
        if (step != 0 && (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) || Editor.IsFocused))
            SwitchTab(step, tabs, whispers);
        if (strip.SceneToggled)
            scene.OnlyScene = !scene.OnlyScene;

        if (strip.NamesToggled)
            ToggleNames();

        if (strip.SnooperToggled)
            ToggleSnooper();

        if (ConversationOf(strip.CloseId) is { } closed)
            Close(closed);

        var conversation = ConversationOf(activeTabId);
        var activeTab = conversation?.Tab ?? tabs.First(tab => tab.Id == activeTabId);
        if (conversation is null)
            lastRegularTabId = activeTabId;
        else
        {
            // Schrift und RP-Farben wie im Tab, der sonst das Geflüsterte zeigt.
            var tellTab = tabs.FirstOrDefault(tab => tab.Preset == TabPreset.Tell) ?? tabs[0];
            conversation.Tab.FontSize = tellTab.FontSize;
            conversation.Tab.RpColors = tellTab.RpColors;
            conversation.Tab.MessageGap = tellTab.MessageGap;
        }

        if (strip.SettingsRequested)
            settings.Open(SettingsWindow.Page.General);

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
        inputBar.Select(activeTab);
        inputBar.ShowPreview = configuration.ShowInputPreview;
        Func<ChatEntry, bool> shows = conversation is null
            ? entry => activeTab.Shows(entry.Type)
            : conversation.Shows;
        var footer = inputBar.HeightFor(activeTab);
        if (Theme.GameLook)
            footer += ChatTabStrip.Height + TabGap;

        DrawMessages(activeTab, shows, entries, footer);
        FrameTiming.Mark("Verlauf");
        inputBar.HidePreview = Editor.IsOpen;
        inputBar.UseWindow = configuration.UseWritingWindow;
        inputBar.KeepFocus = configuration.KeepInputFocus;
        inputBar.Draw(activeTab);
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
            ? state.CountUnread(
                entries,
                (tab.Channels.Count, scene.Version, RangeFilter),
                entry => tab.Shows(entry.Type) && !entry.IsDivider && !Hides(entry))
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

    private void DrawMessages(
        ChatTab tab,
        Func<ChatEntry, bool> shows,
        IReadOnlyList<ChatEntry> entries,
        float footerHeight)
    {
        // Im Spiel-Look stehen die Nachrichten wie dort so dicht wie die Zeilen in ihnen.
        using var dense = ImRaii.PushStyle(
            ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemSpacing with { Y = 0 }, Theme.GameLook);

        var state = StateOf(tab, entries);
        using (PushMessageGap(tab))
        {
            if (state.Following)
                StayAtEnd(tab, state, shows, entries);
            else
                KeepPlace(state, shows, entries);
        }

        // Von der Bildlaufleiste des Spiel-Looks gewünscht.
        if (state.ScrollTo is { } target)
        {
            ImGuiP.SetNextWindowScroll(new Vector2(-1, target));
            state.ScrollTo = null;
        }

        // Im Spiel-Look steht links davon die Bildlaufleiste, wie dort.
        var gameLook = Theme.GameLook;
        if (gameLook)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + GameChrome.Gutter);

        // Eigener Scrollbereich; negative Höhe lässt unten Platz für die Eingabe.
        using (var child = ImRaii.Child(
            $"##messages{tab.Id}",
            new Vector2(0, -footerHeight),
            true,
            gameLook ? ImGuiWindowFlags.NoScrollbar : ImGuiWindowFlags.None))
        {
            if (child.Success)
            {
                using var gap = PushMessageGap(tab);
                DrawHistory(tab, state, shows, entries);
            }
        }

        if (gameLook)
            DrawScrollbar(state);
    }

    /// <summary>
    /// Der im Tab eingestellte Abstand kommt zu dem zwischen den Nachrichten hinzu. Jede Nachricht
    /// ist eine Zeile für sich, deshalb trennt er Beitrag von Beitrag. Nur für den Verlauf und
    /// alles, was seine Höhe ausrechnet: Unter ihm soll die Eingabe nicht weiter rutschen.
    /// </summary>
    private static IDisposable PushMessageGap(ChatTab tab)
    {
        var gap = tab.ValidMessageGap() * ImGuiHelpers.GlobalScale;
        var spacing = ImGui.GetStyle().ItemSpacing;
        return ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, spacing with { Y = spacing.Y + gap }, gap > 0);
    }

    /// <summary>Spiel-Look: die Leiste links neben dem Verlauf, eingestellt auf dessen Stand.</summary>
    private void DrawScrollbar(TabState state)
    {
        if (state.View is not { } view)
            return;

        var bottom = view.Position.Y + view.Height;
        var target = scrollbar.Draw(
            "##scrollbar", view.Position.X - GameChrome.Gutter / 2, view.Position.Y, bottom, view.Scroll, view.MaxScroll, view.Height);
        if (target is not { } wanted)
            return;

        state.ScrollTo = wanted;
        state.Following = wanted >= view.MaxScroll - 1f;
    }

    private void DrawHistory(ChatTab tab, TabState state, Func<ChatEntry, bool> shows, IReadOnlyList<ChatEntry> entries)
    {
        // Der Griff oben rechts liegt im Verlauf, sonst bekäme er die Maus nicht.
        if (Theme.GameLook && !configuration.LockWindow
            && grip.Draw(DrawnPosition, DrawnSize, new Vector2(320, 200) * ImGuiHelpers.GlobalScale) is { } wanted)
        {
            resize = wanted;
        }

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
        state.View = new HistoryView(ImGui.GetWindowPos(), ImGui.GetWindowHeight(), scroll, ImGui.GetScrollMaxY());

        // Die Schriftgröße gilt nur für den Verlauf dieses Tabs.
        using var font = fonts.Push(tab.FontSize);

        ChatLink? hoveredLink = null;
        ChatEntry? hoveredEntry = null;

        var width = ImGui.GetContentRegionAvail().X;
        var shape = new LineShape(
            width,
            ImGui.GetFont(),
            ImGui.GetFontSize(),
            configuration.ShowTimestamps,
            configuration.ShowWorldNames,
            mask.Enabled,
            tab.RpColors ? MarkerShape() : 0,
            Theme.GameLook);
        state.Shape = shape;

        // 0 = Umbruch am rechten Fensterrand.
        ImGui.PushTextWrapPos(0f);
        var budget = MeasuresPerFrame;
        foreach (var entry in entries)
        {
            if (!shows(entry) || Hides(entry))
                continue;

            // Noch nicht in dieser Form gemessen (andere Breite, Schrift, Zeitstempel): Bis
            // dahin gilt die alte Höhe, sonst eine Zeile.
            var exact = lineHeights.TryGet(entry, shape, out var height);
            if (!exact)
                height = lineHeights.Previous(entry) ?? ImGui.GetTextLineHeight();

            // Außerhalb des Sichtbaren genügt es, den Platz zu belegen. Ungemessenes kommt
            // nach und nach dran, Sichtbares immer sofort.
            if (!ImGui.IsRectVisible(new Vector2(width, height)) && (exact || budget-- <= 0))
            {
                ImGui.Dummy(new Vector2(width, height));
                continue;
            }

            var top = ImGui.GetCursorScreenPos().Y;
            var hit = ChatMessageRenderer.Draw(
                entry, configuration.ShowTimestamps, configuration.ShowWorldNames, ColorOf, mask, tab.RpColors);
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

        clicks.Handle(hoveredEntry, hoveredLink, player => Whisper(player.Name, player.World, entries));

        if (state.Following)
            ImGui.SetScrollHereY(1f);

        state.SeenId = LatestId(entries);
    }

    private int MarkerShape()
    {
        var shape = 0;
        foreach (var mark in configuration.HiddenMarkers)
            shape |= 1 << (int)mark;

        // Ohne eigene Farbe erkennt das Plugin Rede nur in Emotes und lässt sie sonst stehen.
        return shape != 0 && ChatColors.QuotesEverywhere ? shape | 1 : shape;
    }

    /// <summary>
    /// Kommt etwas Neues, während die Ansicht am Ende steht, wird es vorab gemessen und
    /// gleich ans neue Ende gescrollt. Sonst stünde der Text für ein Bild falsch: Fällt bei
    /// vollem Verlauf oben eine lange Nachricht weg, klaffte unten kurz eine Lücke. Vor dem
    /// Öffnen des Scrollbereichs aufrufen.
    /// </summary>
    private void StayAtEnd(ChatTab tab, TabState state, Func<ChatEntry, bool> shows, IReadOnlyList<ChatEntry> entries)
    {
        // Wer gerade am Mausrad dreht, scrollt selbst.
        if (state.Drawn.Count == 0 || ReferenceEquals(state.Drawn, entries) || ImGui.GetIO().MouseWheel != 0)
            return;

        var shown = entries.Where(entry => shows(entry) && !Hides(entry)).ToList();
        var fresh = shown.Where(entry => lineHeights.Previous(entry) is null).Take(MeasuresPerFrame).ToList();
        if (fresh.Count > 0)
        {
            using var font = fonts.Push(tab.FontSize);
            HiddenLayout.Run(state.Shape.Width, () =>
            {
                ImGui.PushTextWrapPos(0f);
                foreach (var entry in fresh)
                {
                    var top = ImGui.GetCursorScreenPos().Y;
                    ChatMessageRenderer.Draw(
                        entry, configuration.ShowTimestamps, configuration.ShowWorldNames, ColorOf, mask, tab.RpColors);
                    lineHeights.Set(
                        entry, state.Shape, ImGui.GetCursorScreenPos().Y - top - ImGui.GetStyle().ItemSpacing.Y);
                }

                ImGui.PopTextWrapPos();
            });
        }

        // Dieselben Höhen wie gleich beim Zeichnen; ImGui begrenzt den Scrollstand aufs Ende.
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var total = shown.Sum(entry => (lineHeights.Previous(entry) ?? state.Shape.FontSize) + spacing) - spacing;
        if (total <= 0)
            return;

        ImGui.SetNextWindowContentSize(new Vector2(0, total));
        ImGuiP.SetNextWindowScroll(new Vector2(-1, total));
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
            entry => shows(entry) && !Hides(entry) && lineHeights.TryGet(entry, state.Shape, out var height)
                ? height + spacing
                : 0,
            state.ScrollY);

        if (removed > 0)
            ImGuiP.SetNextWindowScroll(new Vector2(-1, Math.Max(0, state.ScrollY - removed)));
    }

    /// <summary>
    /// Die Szene oder die Reichweite blendet die Nachricht aus. Personen der Szene hört man
    /// auch von weiter weg: Mit ihnen spielt man gerade.
    /// </summary>
    private bool Hides(ChatEntry entry) =>
        scene.Hides(entry)
        || (configuration.LimitChatRange && ChatRange.IsBeyond(entry, configuration.ChatRangeYalms)
            && !scene.IsMember(entry));

    /// <summary>Ändert sich, sobald die Reichweite anders entscheidet; 0 ohne Reichweite.</summary>
    private int RangeFilter => configuration.LimitChatRange ? ChatRange.Clamp(configuration.ChatRangeYalms) : 0;

    /// <summary>Balken am linken Rand: Gold bei Ansprache, sonst für Personen der Szene.</summary>
    private void MarkLine(ChatEntry entry, float top)
    {
        var mention = entry.IsMention && configuration.HighlightMentions;
        if (!mention && !scene.IsMember(entry))
            return;

        var scale = ImGuiHelpers.GlobalScale;
        var (inset, thickness) = Theme.Compact ? (scale, 2 * scale) : (2 * scale, 3 * scale);
        var left = ImGui.GetWindowPos().X + inset;
        var bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y;
        var color = mention ? Theme.Gold : Theme.Accent;
        var draw = ImGui.GetWindowDrawList();

        draw.AddRectFilled(new Vector2(left, top), new Vector2(left + thickness, bottom), ImGui.GetColorU32(color));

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

    private void Whisper(string name, string? world, IReadOnlyList<ChatEntry> entries)
    {
        activeTabId = conversations.OpenWith(name, world, LatestId(entries)).Tab.Id;
        inputBar.Focus();
    }

    // Ein weiter oben stehender Block kann den neuesten Teil enthalten.
    private long LatestId(IReadOnlyList<ChatEntry> entries)
    {
        if (!ReferenceEquals(latest.Entries, entries))
            latest = (entries, entries.Count > 0 ? entries.Max(entry => entry.LastId) : 0);

        return latest.Id;
    }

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

        // Geöffnet wird außerhalb dieses Menüs, sonst hinge das neue daran und schlösse mit ihm.
        if (ImGui.Selectable(L.ChatRangeMenu))
            rangeRequested = true;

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

    // Im Optionsmenü gewählt, im selben Bild noch außerhalb davon geöffnet.
    private bool rangeRequested;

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

        /// <summary>Lage und Scrollstand des Verlaufs in diesem Bild, für die Bildlaufleiste.</summary>
        public HistoryView? View { get; set; }

        /// <summary>Scrollstand, den die Bildlaufleiste fürs nächste Bild verlangt.</summary>
        public float? ScrollTo { get; set; }

        /// <summary>Die damals gezeichneten Nachrichten und womit ihre Höhe gemessen wurde.</summary>
        public IReadOnlyList<ChatEntry> Drawn { get; set; } = [];

        public LineShape Shape { get; set; }

        // Das letzte Ergebnis von CountUnread und wofür es gilt.
        private IReadOnlyList<ChatEntry>? countedEntries;
        private (long SeenId, (int, int, int) Filter) countedFor;
        private int unread;

        /// <summary>
        /// Zählt Ungelesenes nur neu, wenn sich etwas geändert hat, statt in jedem Bild den
        /// ganzen Verlauf durchzugehen.
        /// </summary>
        /// <param name="filter">Ändert sich, sobald <paramref name="counts"/> anders entscheidet.</param>
        public int CountUnread(IReadOnlyList<ChatEntry> entries, (int, int, int) filter, Func<ChatEntry, bool> counts)
        {
            if (!ReferenceEquals(countedEntries, entries) || countedFor != (SeenId, filter))
            {
                countedEntries = entries;
                countedFor = (SeenId, filter);
                unread = entries.Count(entry => entry.LastId > SeenId && counts(entry));
            }

            return unread;
        }
    }
}

/// <summary>Wo der Verlauf steht und wie weit er gescrollt ist.</summary>
public readonly record struct HistoryView(Vector2 Position, float Height, float Scroll, float MaxScroll);
