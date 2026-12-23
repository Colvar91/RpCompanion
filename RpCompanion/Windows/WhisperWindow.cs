using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Ein Fenster des Messengers: oben die Person, darunter, was man sich geflüstert hat, und die
/// Antwortzeile. Welches Gespräch darin steht, bestimmt <see cref="WhisperWindows"/>.
/// </summary>
public sealed class WhisperWindow : ThemedWindow
{
    // In Pixeln bei Skalierung 1.
    private static readonly Vector2 StartSize = new(400, 290);
    private static readonly Vector2 SmallestSize = new(260, 200);

    // So oft wird nachgesehen, ob die Person noch in der Nähe ist.
    private const long LookupInterval = 1000;

    // Spiel-Look: Fenster sind dort fast deckend, egal wie durchsichtig der Chat ist.
    private const float GameWindowOpacity = 0.93f;
    private static readonly Vector4 GameTitle = new(0.94f, 0.93f, 0.89f, 1f);

    private readonly int number;
    private readonly ChatWindow chat;
    private readonly ChatLogService chatLog;
    private readonly Configuration configuration;
    private readonly HistoryPane history;
    private readonly ChatMenu personMenu;
    private readonly ChatFonts fonts;
    private readonly WindowTitleFont titleFont;
    private readonly NameMask mask;
    private readonly ChatScreenAreas areas;
    private readonly Func<string, string?, string?> describe;
    private readonly Func<bool> reducedMotion;

    private HistoryState state = new();
    private (string Name, string? World)? lastPerson;
    private (long Tick, string? Text) details;
    private (string Me, string Other) speakers = (string.Empty, string.Empty);
    private long lastDrawTick;
    private bool focused;
    private bool gameStyle;

    /// <param name="number">Die wievielte es ist; davon hängt ab, wo es beim ersten Mal aufgeht.</param>
    /// <param name="describe">Kurze Angaben zu einer Person in der Nähe, sonst null.</param>
    public WhisperWindow(
        int number,
        ChatWindow chat,
        ChatLogService chatLog,
        Configuration configuration,
        HistoryPane history,
        ChatInputBar input,
        ChatMenu personMenu,
        ChatFonts fonts,
        WindowTitleFont titleFont,
        NameMask mask,
        ChatScreenAreas areas,
        Func<string, string?, string?> describe,
        Func<bool> reducedMotion)
        : base($"RP Messenger###RpCompanionWhisper{number}")
    {
        this.number = number;
        this.chat = chat;
        this.chatLog = chatLog;
        this.configuration = configuration;
        this.history = history;
        this.personMenu = personMenu;
        this.fonts = fonts;
        this.titleFont = titleFont;
        this.mask = mask;
        this.areas = areas;
        this.describe = describe;
        this.reducedMotion = reducedMotion;
        Input = input;
        history.Whisper = player => chat.OpenWhisper(player.Name, player.World);
        history.Speaker = entry => entry.Type switch
        {
            XivChatType.TellOutgoing => speakers.Me,
            XivChatType.TellIncoming => speakers.Other,
            _ => null,
        };

        Size = StartSize;
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = SmallestSize,
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        // Escape soll das Gespräch nicht schließen, nur die Eingabe verlassen.
        RespectCloseHotkey = false;
    }

    /// <summary>Das Gespräch in diesem Fenster; null, solange es frei ist.</summary>
    public Conversation? Conversation { get; private set; }

    public ChatInputBar Input { get; }

    /// <summary>Wahr, wenn das Fenster mit einem Gespräch gerade auf dem Bildschirm ist.</summary>
    public bool IsShown => Conversation is not null && Environment.TickCount64 - lastDrawTick < 500;

    public bool HasFocus => IsShown && focused;

    public bool WasWith(Conversation conversation) =>
        lastPerson is { } person && conversation.IsWith(person.Name, person.World);

    /// <param name="drafts">Wo der angefangene Text des Gesprächs bisher lag.</param>
    public void Show(Conversation conversation, ChatInputBar drafts)
    {
        Conversation = conversation;
        lastPerson = (conversation.Name, conversation.World);
        state = new HistoryState { SeenId = conversation.SeenId };
        details = default;
        drafts.HandOver(conversation.Tab, Input);
        IsOpen = true;
    }

    /// <summary>Gibt das Fenster wieder frei; angefangener Text bleibt für das nächste Mal liegen.</summary>
    public void Release(ChatInputBar drafts)
    {
        if (Conversation is { } conversation)
            Input.HandOver(conversation.Tab, drafts);

        Conversation = null;
        IsOpen = false;
        focused = false;
    }

    public void Reset()
    {
        Input.Reset();
        Conversation = null;
        lastPerson = null;
        IsOpen = false;
        focused = false;
    }

    // Nur zusammen mit dem Chat, also nicht in Zwischensequenzen oder ohne Charakter.
    public override bool DrawConditions() => Conversation is not null && chat.IsShown;

    protected override Look Look => configuration.ChatLook();

    public override void PreDraw()
    {
        // Was von selbst aufgeht, darf einem nicht die Tastatur wegnehmen.
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

        // Nur beim ersten Mal: Danach merkt sich ImGui den Platz, und das Fenster bleibt im Bild.
        Position = ImGuiP.FindWindowByName(WindowName).IsNull ? StartPosition() : null;
        PositionCondition = ImGuiCond.FirstUseEver;

        // Im Spiel-Look zeichnet Draw den Hintergrund selbst, mit weichem Rand.
        BgAlpha = configuration.GameLook ? 0 : configuration.WindowOpacity;
        base.PreDraw();

        // Der Chat des Spiels hat keinen Rahmen, seine Fenster schon: Dafür braucht es mehr Rand.
        gameStyle = configuration.GameLook;
        if (!gameStyle)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(11, 11) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6, 6) * scale);

        // Die Striche in der Ecke zeichnet DrawGameFrame.
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Vector4.Zero);
    }

    public override void PostDraw()
    {
        if (gameStyle)
        {
            ImGui.PopStyleColor(3);
            ImGui.PopStyleVar(2);
        }

        base.PostDraw();
    }

    private Vector2 StartPosition()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var screen = ScreenClamp.ScreenOf(chat.DrawnPosition, chat.DrawnSize);
        return WhisperPlacement.Start(
            number, StartSize * scale, screen, new ScreenArea(chat.DrawnPosition, chat.DrawnSize), scale);
    }

    public override void Draw()
    {
        if (Conversation is not { } conversation)
            return;

        lastDrawTick = Environment.TickCount64;
        ChatWindow.ReportArea(areas, $"whisper{number}");
        using var font = fonts.Push(0);

        var tab = conversation.Tab;
        var entries = chatLog.GetEntries();
        conversation.StyleLike(configuration.Tabs);
        Input.Select(tab);
        Input.ShowPreview = configuration.ShowInputPreview;
        Input.KeepFocus = configuration.KeepInputFocus;
        if (conversation.TakeFocus())
            Input.Focus();

        var unread = state.CountUnread(
            entries, default, entry => entry.Type == XivChatType.TellIncoming && conversation.Shows(entry));
        if (Theme.GameLook)
            DrawGameHeader(conversation, unread);
        else
            DrawHeader(conversation, unread);

        speakers = Conversation.Speakers(
            mask.OwnName ?? L.You, mask.Enabled ? mask.Name(conversation.Name) : conversation.Name, shorten: !mask.Enabled);
        history.Draw(tab, state, conversation.Shows, entries, Input.HeightFor(tab));
        Input.Draw(tab);

        // Gelesen ist es erst, wenn man sich dem Fenster zuwendet: Es geht auch von selbst auf.
        focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        if (focused || ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows))
            state.SeenId = history.LatestId(entries);

        if (focused)
            chat.LastWhisper = conversation;

        conversation.SeenId = state.SeenId;
        FrameTiming.Mark("Messenger");
    }

    /// <summary>Name, Angaben zur Person und die Knöpfe. Ungelesenes lässt die Sprechblase leuchten.</summary>
    private void DrawHeader(Conversation conversation, int unread)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = ImGui.GetTextLineHeight() + 4 * scale;
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var start = ImGui.GetCursorPos();
        var buttons = start.X + ImGui.GetContentRegionAvail().X - 3 * side - 2 * spacing;

        var tell = ChatColors.Get(ChatColor.Tell);
        var glow = Pulse(unread);
        ImGui.SetCursorPosY(start.Y + 2 * scale);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Vector4.Lerp(Theme.Muted, tell, glow), FontAwesomeIcon.CommentDots.ToIconString());

        ImGui.SameLine();
        var name = mask.Enabled ? mask.Name(conversation.Name)
            : configuration.ShowWorldNames ? conversation.FullName
            : conversation.Name;
        DrawName(name, unread > 0 ? tell : Theme.Gold, Details(conversation), buttons - spacing);

        DrawButtons(conversation, new Vector2(buttons, start.Y), side);
        ImGui.Separator();
    }

    /// <summary>Wie stark Ungelesenes gerade leuchtet, 0 bis 1.</summary>
    private float Pulse(int unread) =>
        unread == 0 ? 0f : reducedMotion() ? 1f : 0.65f + 0.35f * MathF.Sin((float)ImGui.GetTime() * 5f);

    private void DrawButtons(Conversation conversation, Vector2 position, float side)
    {
        ImGui.SetCursorPos(position);
        if (ChatTabStrip.DrawIconButton("##person", FontAwesomeIcon.EllipsisH, side, false, L.PersonActions))
            personMenu.OpenPerson(new PlayerLink(0, 0, conversation.Name, conversation.World, conversation.WorldId));

        personMenu.Draw(whisper: null);

        ImGui.SameLine();
        if (ChatTabStrip.DrawIconButton("##minimize", FontAwesomeIcon.Minus, side, false, L.MinimizeConversation))
            conversation.Minimize();

        ImGui.SameLine();
        if (ChatTabStrip.DrawIconButton("##close", FontAwesomeIcon.Times, side, false, L.CloseConversation))
            chat.Close(conversation);
    }

    /// <summary>
    /// Spiel-Look: Rahmen und Titelzeile wie bei den Fenstern des Spiels. Groß steht der Name da,
    /// klein dahinter Welt und Angaben; Ungelesenes lässt ihn golden leuchten.
    /// </summary>
    private void DrawGameHeader(Conversation conversation, int unread)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var min = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var height = 35 * scale;
        var draw = ImGui.GetWindowDrawList();
        GameChrome.DrawWindow(draw, min, min + size, height, GameWindowOpacity, focused);

        var corner = min + size - new Vector2(4 * scale);
        var grip = 9 * scale;
        var overGrip = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem)
            && ImGui.IsMouseHoveringRect(corner - new Vector2(grip), min + size, false);
        draw.PushClipRect(min, min + size, false);
        GameChrome.DrawResizeStripes(draw, corner, grip, overGrip);
        draw.PopClipRect();

        var side = 21 * scale;
        var gap = 5 * scale;
        var left = ImGui.GetStyle().WindowPadding.X + 2 * scale;
        var buttons = size.X - 9 * scale - 3 * side - 2 * gap;
        using (ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(gap, 0)))
            DrawButtons(conversation, new Vector2(buttons, (height - side) / 2), side);

        var end = min.X + buttons - 6 * scale;
        var name = mask.Enabled ? mask.Name(conversation.Name) : conversation.Name;
        var world = !mask.Enabled && configuration.ShowWorldNames ? conversation.World : null;
        var details = string.Join("  ", new[] { world, Details(conversation) }.Where(text => !string.IsNullOrEmpty(text)));

        draw.PushClipRect(min, new Vector2(end, min.Y + height), true);
        var glow = Pulse(unread);
        var x = min.X + left;
        if (glow > 0)
        {
            GameChrome.AddGlowDot(draw, new Vector2(x + 3 * scale, min.Y + height / 2), (2 + glow) * scale);
            x += 13 * scale;
        }

        float baseline;
        using (titleFont.Push(name))
        {
            var title = ImGui.CalcTextSize(name);
            var position = new Vector2(x, min.Y + MathF.Round((height - title.Y) / 2));
            baseline = position.Y + Ascent();
            Theme.AddText(draw, position, ImGui.GetColorU32(GameTitle), name);
            if (glow > 0)
                GameChrome.AddGlowText(draw, position, name, glow);

            x += title.X;
        }

        if (details.Length > 0)
        {
            x += 9 * scale;
            var muted = ImGui.GetColorU32(new Vector4(0.70f, 0.70f, 0.70f, 1f));
            Theme.AddText(draw, new Vector2(x, MathF.Round(baseline - Ascent())), muted, details);
            x += ImGui.CalcTextSize(details).X;
        }

        draw.PopClipRect();
        if (x > end && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, new Vector2(end, min.Y + height), false))
            ShowFullName(name, details);

        ImGui.SetCursorPos(new Vector2(ImGui.GetStyle().WindowPadding.X, height + 6 * scale));
    }

    /// <summary>So weit steht die Grundlinie der jetzigen Schrift unter ihrer Oberkante.</summary>
    private static float Ascent() => ImGui.GetFont().Ascent * ImGui.GetFontSize() / ImGui.GetFont().FontSize;

    private static void ShowFullName(string name, string? details)
    {
        using var tooltip = ImRaii.Tooltip();
        ImGui.TextUnformatted(name);
        if (string.IsNullOrEmpty(details))
            return;

        using var muted = ImRaii.PushColor(ImGuiCol.Text, Theme.Muted);
        ImGui.TextUnformatted(details);
    }

    /// <summary>In einem schmalen Fenster ist beides abgeschnitten und steht im Tooltip.</summary>
    private static void DrawName(string name, Vector4 color, string? details, float end)
    {
        var from = ImGui.GetCursorScreenPos();
        var room = end - ImGui.GetCursorPosX();
        var width = ImGui.CalcTextSize(name).X;
        ImGui.PushClipRect(from, from + new Vector2(Math.Max(0, room), ImGui.GetTextLineHeight() + 4), true);

        // Namen nie als Format-String ausgeben.
        using (ImRaii.PushColor(ImGuiCol.Text, color))
            ImGui.TextUnformatted(name);

        if (details is not null)
        {
            ImGui.SameLine();
            using var muted = ImRaii.PushColor(ImGuiCol.Text, Theme.Muted);
            ImGui.TextUnformatted(details);
            width += ImGui.GetStyle().ItemSpacing.X + ImGui.CalcTextSize(details).X;
        }

        ImGui.PopClipRect();
        if (width <= room || !ImGui.IsWindowHovered()
            || !ImGui.IsMouseHoveringRect(from, from + new Vector2(room, ImGui.GetTextLineHeight())))
        {
            return;
        }

        ShowFullName(name, details);
    }

    private string? Details(Conversation conversation)
    {
        // Die Freie Gesellschaft verriete auf einem Screenshot, wer es ist.
        if (mask.Enabled)
            return null;

        var now = Environment.TickCount64;
        if (details.Tick == 0 || now - details.Tick > LookupInterval)
            details = (now, describe(conversation.Name, conversation.World));

        return details.Text;
    }
}
