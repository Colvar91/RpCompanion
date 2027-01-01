using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Fenster direkt über dem Chat (ohne Platz darüber: darunter), das nur zeigt, was das
/// Ziel sagt und tut. Wandert mit dem Chat mit und ist genauso breit. Von sich aus so hoch,
/// dass rund 1000 Zeichen ohne Scrollen hineinpassen; am äußeren Rand lässt sich die Höhe
/// selbst ziehen, ein Doppelklick dort stellt wieder die automatische ein.
/// </summary>
public sealed class SnooperWindow : ThemedWindow
{
    // So viele Nachrichten der Person werden höchstens gezeichnet.
    private const int MaxLines = 50;

    // So viel Text soll ohne Scrollen sichtbar sein.
    private const int VisibleChars = 1000;

    // Typischer Text, an dem die mittlere Zeichenbreite gemessen wird.
    private const string Sample =
        "Sie lehnt sich mit verschränkten Armen an den Tresen und lässt den Blick langsam durch die Taverne wandern. ";

    // In Pixeln bei Skalierung 1.
    private const float DefaultHeight = 300;
    private const float MinHeight = 70;
    private const float MaxHeight = 4000;

    private readonly ChatWindow chat;
    private readonly ChatLogService chatLog;
    private readonly Configuration configuration;
    private readonly Action saveConfiguration;
    private readonly Snooper snooper;
    private readonly NameMask mask;
    private readonly ChatFonts fonts;
    private readonly ItemTooltip itemTooltip;
    private readonly Func<(string Name, string? World)?> target;
    private readonly ChatScreenAreas areas;
    private readonly MessageClicks clicks;
    private readonly HistorySelection selection;

    // Liegt das Fenster unter dem Chat, wird es am unteren Rand gezogen.
    private bool below;
    private bool following = true;

    // Höhe für 1000 Zeichen bei der aktuellen Breite und Schrift, 0 bis zur ersten Messung.
    private float neededHeight;

    // Tatsächlich gezeigte Höhe im letzten Bild.
    private float shownHeight;

    // Nach dem Doppelklick soll ein Zittern der Hand die Höhe nicht gleich wieder ändern.
    private bool justReset;
    private float lastScroll;

    // Spiel-Look: die Bildlaufleiste links, ihre Spalte und was sie fürs nächste Bild verlangt.
    private readonly GameChrome.Scrollbar scrollbar = new();
    private HistoryView? view;
    private float? scrollTo;
    private float gutter;

    // Die zuletzt gezeichneten Nachrichten und die Breite, in der sie umbrochen wurden.
    private List<ChatEntry> drawn = [];
    private float contentWidth;
    private (string Name, string? World)? lastPerson;

    public SnooperWindow(
        ChatWindow chat,
        ChatLogService chatLog,
        Configuration configuration,
        Action saveConfiguration,
        Snooper snooper,
        NameMask mask,
        ChatFonts fonts,
        ItemTooltip itemTooltip,
        Func<(string Name, string? World)?> target,
        ChatScreenAreas areas,
        MessageClicks clicks,
        HistorySelection selection)
        : base("Snooper###RpCompanionSnooper")
    {
        this.chat = chat;
        this.chatLog = chatLog;
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.snooper = snooper;
        this.mask = mask;
        this.fonts = fonts;
        this.itemTooltip = itemTooltip;
        this.target = target;
        this.areas = areas;
        this.clicks = clicks;
        this.selection = selection;

        // Escape soll den Snooper nicht schließen.
        RespectCloseHotkey = false;
        IsOpen = configuration.SnooperOpen;
    }

    /// <summary>Selbst gezogene Höhe, sonst die für 1000 Zeichen.</summary>
    private float WantedHeight
    {
        get
        {
            var scale = ImGuiHelpers.GlobalScale;
            if (configuration.SnooperHeight > 0)
                return Math.Clamp(configuration.SnooperHeight, MinHeight, MaxHeight) * scale;

            return neededHeight > 0 ? neededHeight : DefaultHeight * scale;
        }
    }

    public void Toggle(bool? open = null)
    {
        IsOpen = open ?? !IsOpen;
        configuration.SnooperOpen = IsOpen;
        saveConfiguration();
    }

    public override void OnClose()
    {
        if (!configuration.SnooperOpen)
            return;

        configuration.SnooperOpen = false;
        saveConfiguration();
    }

    // Nur zusammen mit dem Chat, also nicht in Zwischensequenzen oder ohne Charakter.
    public override bool DrawConditions() => chat.IsShown;

    protected override Look Look => configuration.ChatLook();

    public override void PreDraw()
    {
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoSavedSettings;

        // Über den Chat, wenn dort genug Platz ist, sonst darunter; reicht beides nicht,
        // auf die größere Seite und so hoch, wie es geht.
        var screen = ScreenClamp.ScreenOf(chat.DrawnPosition, chat.DrawnSize);
        var chatBottom = chat.DrawnPosition.Y + chat.DrawnSize.Y;
        var above = chat.DrawnPosition.Y - screen.Position.Y;
        var underneath = screen.Position.Y + screen.Size.Y - chatBottom;
        var wanted = WantedHeight;
        below = wanted > above && (wanted <= underneath || underneath > above);

        var height = Math.Max(MinHeight * ImGuiHelpers.GlobalScale, Math.Min(wanted, below ? underneath : above));
        shownHeight = height;
        var top = below ? chatBottom : chat.DrawnPosition.Y - height;

        Position = new Vector2(chat.DrawnPosition.X, top);
        PositionCondition = ImGuiCond.Always;
        Size = new Vector2(chat.DrawnSize.X, height) / ImGuiHelpers.GlobalScale;
        SizeCondition = ImGuiCond.Always;

        // Im Spiel-Look zeichnet Draw den Hintergrund selbst, mit weichem Rand.
        BgAlpha = configuration.GameLook ? 0 : configuration.WindowOpacity;
        base.PreDraw();
    }

    public override void Draw()
    {
        FrameTiming.Mark("Schreibfenster");
        if (Theme.GameLook)
            Theme.DrawGameBackground(configuration.GameBackgroundOpacity());

        using var font = fonts.Push(0);

        // Auch hier sollen Tooltips des Spiels nicht aufgehen.
        ChatWindow.ReportArea(areas, "snooper");

        if (target() is { } person)
            snooper.Follow(person.Name, person.World);

        if (snooper.Person != lastPerson)
        {
            lastPerson = snooper.Person;
            following = true;
        }

        if (!configuration.LockWindow)
            DrawResizeEdge();

        DrawHeader();
        DrawMessages(ImGui.GetCursorPosY());
        FrameTiming.Mark("Snooper");
    }

    /// <summary>Ein schmaler Streifen am äußeren Rand ändert beim Ziehen die Höhe.</summary>
    private void DrawResizeEdge()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var cursor = ImGui.GetCursorPos();
        var windowSize = ImGui.GetWindowSize();
        var edge = Math.Min(5 * scale, ImGui.GetStyle().WindowPadding.Y);

        ImGui.SetCursorPos(new Vector2(0, below ? windowSize.Y - edge : 0));
        ImGui.InvisibleButton("##resize", new Vector2(windowSize.X, edge));
        if (ImGui.IsItemHovered() || ImGui.IsItemActive())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            if (!ImGui.IsItemActive())
            {
                using var hint = ImRaii.Tooltip();
                ImGui.TextUnformatted(L.SnooperResize);
            }
        }

        // Doppelklick: wieder so hoch, dass 1000 Zeichen hineinpassen.
        if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
        {
            configuration.SnooperHeight = 0;
            justReset = true;
            saveConfiguration();
        }
        else if (!ImGui.IsItemActive())
        {
            justReset = false;
        }
        else if (!justReset && ImGui.GetIO().MouseDelta.Y != 0)
        {
            var delta = ImGui.GetIO().MouseDelta.Y / scale;
            configuration.SnooperHeight = Math.Clamp(shownHeight / scale + (below ? delta : -delta), MinHeight, MaxHeight);
        }

        if (ImGui.IsItemDeactivatedAfterEdit() || (ImGui.IsItemDeactivated() && configuration.SnooperHeight > 0))
            saveConfiguration();

        ImGui.SetCursorPos(cursor);
    }

    private void DrawHeader()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = ImGui.GetTextLineHeight() + 4 * scale;
        var buttons = 2 * side + ImGui.GetStyle().ItemSpacing.X;
        var start = ImGui.GetCursorPosX();
        var width = ImGui.GetContentRegionAvail().X;

        if (snooper.Person is { } person)
        {
            using (ImRaii.PushFont(UiBuilder.IconFont))
                ImGui.TextColored(Theme.Muted, FontAwesomeIcon.Binoculars.ToIconString());

            ImGui.SameLine();
            var name = mask.Enabled ? mask.Name(person.Name) : person.Name;
            if (!mask.Enabled && configuration.ShowWorldNames && person.World is { Length: > 0 } world)
                name = $"{name} ({world})";

            // Namen nie als Format-String ausgeben.
            using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.Gold);
            ImGui.TextUnformatted(name);
        }
        else
        {
            ImGui.TextColored(Theme.Muted, L.SnooperTitle);
        }

        ImGui.SameLine(start + Math.Max(0, width - buttons));
        var pinTooltip = snooper.Pinned ? L.SnooperUnpin : L.SnooperPin;
        if (ChatTabStrip.DrawIconButton("##pin", FontAwesomeIcon.Thumbtack, side, snooper.Pinned, pinTooltip))
            snooper.TogglePin();

        ImGui.SameLine();
        if (ChatTabStrip.DrawIconButton("##close", FontAwesomeIcon.Times, side, false, L.SnooperClose))
            Toggle(false);
    }

    /// <summary>
    /// Wie im Chat: Neues wird vorab gemessen, damit die Ansicht sofort richtig am Ende
    /// steht. Vor dem Öffnen des Scrollbereichs aufrufen.
    /// </summary>
    private void StayAtEnd(List<ChatEntry> lines, int fontSize, bool rpColors)
    {
        var changed = drawn.Count > 0 && lines.Count > 0 && !drawn.SequenceEqual(lines, ReferenceEqualityComparer.Instance);
        drawn = lines;
        if (!changed || !Follows || ImGui.GetIO().MouseWheel != 0)
            return;

        var total = 0f;
        using var font = fonts.Push(fontSize);
        HiddenLayout.Run(contentWidth, () =>
        {
            var top = ImGui.GetCursorScreenPos().Y;
            foreach (var entry in lines)
            {
                ChatMessageRenderer.Draw(
                    entry, configuration.ShowTimestamps, configuration.ShowWorldNames, itemTooltip.ColorOf, mask, rpColors);
            }

            total = ImGui.GetCursorScreenPos().Y - top - ImGui.GetStyle().ItemSpacing.Y;
        });

        if (total <= 0)
            return;

        ImGui.SetNextWindowContentSize(new Vector2(0, total));
        ImGuiP.SetNextWindowScroll(new Vector2(-1, total));
    }

    /// <param name="childTop">Wo der Verlauf im Fenster beginnt.</param>
    private void DrawMessages(float childTop)
    {
        // Dieselbe Schrift und dieselben RP-Farben wie im RP-Tab.
        var tabs = configuration.Tabs;
        var roleplay = tabs.FirstOrDefault(tab => tab.Preset == TabPreset.Roleplay) ?? tabs.FirstOrDefault();
        var rpColors = roleplay?.RpColors ?? true;
        var lines = chatLog.GetEntries().Where(snooper.Shows).TakeLast(MaxLines).ToList();

        // Wie im Chat: im Spiel-Look ohne Abstand zwischen den Nachrichten.
        using var dense = ImRaii.PushStyle(
            ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemSpacing with { Y = 0 }, Theme.GameLook);

        StayAtEnd(lines, roleplay?.FontSize ?? 0, rpColors);
        if (scrollTo is { } wanted)
        {
            ImGuiP.SetNextWindowScroll(new Vector2(-1, wanted));
            scrollTo = null;
        }

        // Im Spiel-Look wie im Chat: links vom Verlauf die Bildlaufleiste.
        var gameLook = Theme.GameLook;
        gutter = gameLook ? GameChrome.Gutter : 0;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + gutter);
        using (var child = ImRaii.Child(
            "##snooped", Vector2.Zero, false, gameLook ? ImGuiWindowFlags.NoScrollbar : ImGuiWindowFlags.None))
        {
            if (child.Success)
                DrawLines(lines, roleplay?.FontSize ?? 0, rpColors, childTop);
        }

        if (!gameLook || view is not { } shown)
            return;

        var target = scrollbar.Draw(
            "##scrollbar", shown.Position.X - gutter / 2, gutter, shown.Position.Y, shown.Position.Y + shown.Height,
            shown.Scroll, shown.MaxScroll, shown.Height);
        if (target is { } to)
        {
            scrollTo = to;
            following = to >= shown.MaxScroll - 1f;
        }
    }

    private void DrawLines(List<ChatEntry> lines, int fontSize, bool rpColors, float childTop)
    {
        using var font = fonts.Push(fontSize);
        contentWidth = ImGui.GetContentRegionAvail().X;

        neededHeight = HeightFor(VisibleChars, childTop);

        // Wie im Chat: Wer hochscrollt, bleibt dort; sonst folgt die Ansicht dem Ende.
        var scroll = ImGui.GetScrollY();
        if (scroll >= ImGui.GetScrollMaxY() - 1f)
            following = true;
        else if (scroll < lastScroll - 1f)
            following = false;

        lastScroll = scroll;
        view = new HistoryView(ImGui.GetWindowPos(), ImGui.GetWindowHeight(), scroll, ImGui.GetScrollMaxY());

        if (snooper.Person is not { } person)
        {
            ImGui.PushTextWrapPos(0f);
            ImGui.TextColored(Theme.Muted, L.SnooperHint);
            ImGui.PopTextWrapPos();
            return;
        }

        if (lines.Count == 0)
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.Muted);
            ImGui.TextUnformatted(L.SnooperNothingYet(mask.Enabled ? mask.Name(person.Name) : person.Name));
            return;
        }

        ChatLink? hoveredLink = null;
        ChatEntry? hoveredEntry = null;
        selection.Begin(this, HashCode.Combine(
            person, configuration.ShowWorldNames, mask.Word, rpColors, configuration.HiddenMarkers.Count));
        foreach (var entry in lines)
        {
            var hit = ChatMessageRenderer.Draw(
                entry, configuration.ShowTimestamps, configuration.ShowWorldNames, itemTooltip.ColorOf, mask, rpColors,
                selection: selection);
            if (hit.Hovered || hit.Link is not null)
                (hoveredEntry, hoveredLink) = (entry, hit.Link);
        }

        if (hoveredLink is ItemLink item && !selection.IsHeldIn(this))
            itemTooltip.Draw(item.ItemId, item.IsHq);

        clicks.Handle(
            hoveredEntry, hoveredLink, player => chat.OpenWhisper(player.Name, player.World),
            selection.IsIn(this) ? Selected : null);

        if (Follows)
            ImGui.SetScrollHereY(1f);

        if (selection.End(hoveredLink is not null, Selected))
            following = false;

        string Selected() => selection.TextIn(
            lines, entry => ChatMessageRenderer.TextOf(entry, configuration.ShowWorldNames, mask, rpColors, speaker: null));
    }

    /// <summary>Wie im Chat: Beim Markieren bleibt der Text stehen.</summary>
    private bool Follows => following && !selection.IsHeldIn(this);

    /// <summary>
    /// Fensterhöhe, in die so viele Zeichen samt Zeitstempel und Name passen. Hängt nur von
    /// Breite und Schrift ab, nicht von der Höhe selbst, kann also nicht hin- und herspringen.
    /// </summary>
    private float HeightFor(int characters, float childTop)
    {
        // Die Fensterbreite, nicht der freie Platz: Der hängt vom Scrollbalken ab und der
        // wiederum von der Höhe, sonst pendelt beides ständig hin und her. Im Spiel-Look
        // steht die Leiste daneben, dort zählt nur ihre Spalte.
        var style = ImGui.GetStyle();
        var usable = ImGui.GetWindowWidth() - (gutter > 0 ? 0 : style.ScrollbarSize);
        if (usable <= 0)
            return 0;

        var average = ImGui.CalcTextSize(Sample).X / Sample.Length;
        var prefix = ImGui.CalcTextSize("00:00  Vorname Nachname ").X;

        // Etwa ein Zehntel geht beim Umbruch an Wortgrenzen verloren.
        var lines = (int)Math.Ceiling((characters * average + prefix) * 1.1f / usable);
        return childTop + lines * ImGui.GetTextLineHeight() + style.ItemSpacing.Y + style.WindowPadding.Y;
    }
}
