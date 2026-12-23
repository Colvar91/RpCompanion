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
    private static readonly Vector2 SmallestSize = new(250, 150);

    // So oft wird nachgesehen, ob die Person noch in der Nähe ist.
    private const long LookupInterval = 1000;

    private readonly int number;
    private readonly ChatWindow chat;
    private readonly ChatLogService chatLog;
    private readonly Configuration configuration;
    private readonly HistoryPane history;
    private readonly ChatMenu personMenu;
    private readonly ChatFonts fonts;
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
        this.mask = mask;
        this.areas = areas;
        this.describe = describe;
        this.reducedMotion = reducedMotion;
        Input = input;
        history.Whisper = player => chat.OpenWhisper(player.Name, player.World);
        history.Speaker = entry => entry.Type == XivChatType.TellOutgoing ? speakers.Me : speakers.Other;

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

    public bool HasFocus => Conversation is not null && focused && Environment.TickCount64 - lastDrawTick < 500;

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

        if (Theme.GameLook)
        {
            // Wie im Chat endet er über der Eingabe.
            var field = ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - ImGui.GetFrameHeightWithSpacing();
            Theme.DrawGameBackground(configuration.GameBackgroundOpacity(), field);
        }

        var unread = state.CountUnread(
            entries, default, entry => entry.Type == XivChatType.TellIncoming && conversation.Shows(entry));
        DrawHeader(conversation, unread);

        speakers = Conversation.Speakers(
            mask.OwnName ?? L.You, mask.Enabled ? mask.Name(conversation.Name) : conversation.Name, shorten: !mask.Enabled);
        history.Draw(tab, state, conversation.Shows, entries, Input.HeightFor(tab));
        Input.Draw(tab);

        // Gelesen ist es erst, wenn man sich dem Fenster zuwendet: Es geht auch von selbst auf.
        focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        if (focused || ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows))
            state.SeenId = history.LatestId(entries);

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
        var glow = unread == 0 ? 0f : reducedMotion() ? 1f : 0.65f + 0.35f * MathF.Sin((float)ImGui.GetTime() * 5f);
        ImGui.SetCursorPosY(start.Y + 2 * scale);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Vector4.Lerp(Theme.Muted, tell, glow), FontAwesomeIcon.CommentDots.ToIconString());

        ImGui.SameLine();
        var name = mask.Enabled ? mask.Name(conversation.Name)
            : configuration.ShowWorldNames ? conversation.FullName
            : conversation.Name;
        DrawName(name, unread > 0 ? tell : Theme.Gold, Details(conversation), buttons - spacing);

        ImGui.SetCursorPos(new Vector2(buttons, start.Y));
        if (ChatTabStrip.DrawIconButton("##person", FontAwesomeIcon.EllipsisH, side, false, L.PersonActions))
            personMenu.OpenPerson(new PlayerLink(0, 0, conversation.Name, conversation.World, conversation.WorldId));

        personMenu.Draw(whisper: null);

        ImGui.SameLine();
        if (ChatTabStrip.DrawIconButton("##minimize", FontAwesomeIcon.Minus, side, false, L.MinimizeConversation))
            conversation.Minimize();

        ImGui.SameLine();
        if (ChatTabStrip.DrawIconButton("##close", FontAwesomeIcon.Times, side, false, L.CloseConversation))
            chat.Close(conversation);

        if (!Theme.GameLook)
            ImGui.Separator();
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

        using var tooltip = ImRaii.Tooltip();
        ImGui.TextUnformatted(name);
        if (details is not null)
        {
            using var muted = ImRaii.PushColor(ImGuiCol.Text, Theme.Muted);
            ImGui.TextUnformatted(details);
        }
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
