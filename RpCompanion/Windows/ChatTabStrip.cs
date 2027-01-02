using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Ein Flüstergespräch hinter dem Trennstrich.</summary>
public readonly record struct WhisperTab(Guid Id, string Label, string FullName, int Unread);

/// <param name="ActiveId">Der nach diesem Frame gewählte Tab.</param>
/// <param name="MenuRequested">Rechtsklick auf einen Tab: Menü öffnen.</param>
/// <param name="MenuTabId">Auf welchen Tab sich das Menü bezieht.</param>
/// <param name="SettingsRequested">Zahnrad: Einstellungen öffnen.</param>
/// <param name="CloseId">Flüstergespräch, das geschlossen werden soll, sonst leer.</param>
/// <param name="RangeRequested">Zielscheibe: die Chat-Reichweite einstellen.</param>
/// <param name="OpenId">Im Messenger gewähltes Gespräch, sonst leer.</param>
/// <param name="NoviceClicked">Setzling: der Neulings-Knopf des Spiels.</param>
public readonly record struct TabStripResult(
    Guid ActiveId,
    bool MenuRequested,
    Guid MenuTabId,
    bool SettingsRequested,
    Guid CloseId,
    bool NamesToggled = false,
    bool SnooperToggled = false,
    bool RangeRequested = false,
    Guid OpenId = default,
    bool NoviceClicked = false);

/// <summary>
/// Schlanke Tab-Leiste: so breit wie die Namen, der aktive Tab unterstrichen,
/// Ungelesenes als Punkt, rechts das Zahnrad. Hinter einem Trennstrich stehen die
/// Flüstergespräche. Was nicht hinpasst, klappt ein Knopf aus: zuerst die Gespräche, dann
/// auch eigene Tabs; der gewählte bleibt immer zu sehen. Im Spiel-Look stehen die
/// Tabs wie dort in einer grauen, an den Enden runden Leiste, der offene mit einem leuchtenden
/// Punkt vor dem Namen; die runden Knöpfe folgen gleich danach.
/// </summary>
public static class ChatTabStrip
{
    private const string More = "##more";
    private const string Messenger = "##messenger";

    /// <summary>Höhe der Leiste ohne die Trennlinie darunter.</summary>
    public static float Height =>
        ImGui.GetTextLineHeight() + (Theme.GameLook ? 7 : Theme.Compact ? 5 : 9) * ImGuiHelpers.GlobalScale;

    // Abstand des Namens zum Rand des Tabs; im Spiel-Look breiter, dort steht noch der Punkt davor.
    private static float Padding => (Theme.GameLook ? 13 : 7) * ImGuiHelpers.GlobalScale;

    // Wird es im Spiel-Look eng, rücken die Tabs erst zusammen, bevor welche ausklappen.
    private static float TightPadding => (Theme.GameLook ? 9 : 7) * ImGuiHelpers.GlobalScale;

    /// <summary>Eine ausgeklappte Zeile: ein eigener Tab oder ein Gespräch, das man dort auch schließen kann.</summary>
    private readonly record struct Row(Guid Id, string Name, int Unread, bool IsTell);

    /// <param name="messenger">Die Gespräche hinter dem Messenger-Knopf; ohne Messenger null.</param>
    /// <param name="novice">Der Neulings-Knopf hinter dem Zahnrad, wie im Spiel.</param>
    public static TabStripResult Draw(
        IReadOnlyList<ChatTab> tabs,
        Guid activeId,
        Func<ChatTab, int> unreadOf,
        IReadOnlyList<WhisperTab> whispers,
        IReadOnlyList<WhisperTab>? messenger,
        bool namesHidden = false,
        bool snooperOpen = false,
        int? rangeYalms = null,
        NoviceButton novice = NoviceButton.None)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var height = Height;
        var gap = (Theme.Compact && !Theme.GameLook ? 2 : 4) * scale;
        var width = ImGui.GetContentRegionAvail().X;
        var result = new TabStripResult(activeId, false, activeId, false, Guid.Empty);

        var icons = 2 + (namesHidden ? 1 : 0) + (rangeYalms is null ? 0 : 1)
            + (messenger is null ? 0 : 1) + (novice == NoviceButton.None ? 0 : 1);

        // Im Spiel-Look stehen die Knöpfe gleich hinter der Leiste, mit etwas Abstand zu ihr.
        var first = Theme.GameLook ? 8 * scale : gap;
        DrawTabs(tabs, activeId, unreadOf, whispers, width - (height + gap) * icons - (first - gap), height, gap, ref result);

        // Solange Namen verborgen sind, soll man das sehen und mit einem Klick beenden können.
        if (namesHidden)
        {
            ImGui.SameLine(0, first);
            first = gap;
            if (DrawIconButton("##names", FontAwesomeIcon.UserSecret, height, true, L.NamesHidden))
                result = result with { NamesToggled = true };
        }

        // Solange die Reichweite gilt, soll man das sehen und sie schnell ändern können.
        if (rangeYalms is { } yalms)
        {
            ImGui.SameLine(0, first);
            first = gap;
            if (DrawIconButton("##range", FontAwesomeIcon.Bullseye, height, true, L.RangeButton(yalms)))
                result = result with { RangeRequested = true };
        }

        if (messenger is not null)
        {
            ImGui.SameLine(0, first);
            first = gap;
            DrawMessenger(messenger, height, ref result);
        }

        ImGui.SameLine(0, first);
        if (DrawIconButton("##snooper", FontAwesomeIcon.Binoculars, height, snooperOpen, L.SnooperButton))
            result = result with { SnooperToggled = true };

        ImGui.SameLine(0, gap);
        if (DrawIconButton("##gear", FontAwesomeIcon.Cog, height, false, L.OptionsButton))
            result = result with { SettingsRequested = true };

        if (novice != NoviceButton.None)
        {
            ImGui.SameLine(0, gap);
            result = result with { NoviceClicked = DrawNoviceButton(novice, height) };
        }

        // Im Spiel-Look steht die Leiste ganz unten, darunter kommt nichts mehr.
        if (!Theme.GameLook)
            ImGui.Separator();

        return result;
    }

    /// <summary>So viele eigene Tabs und danach Flüstergespräche, wie hinpassen.</summary>
    private static void DrawTabs(
        IReadOnlyList<ChatTab> tabs,
        Guid activeId,
        Func<ChatTab, int> unreadOf,
        IReadOnlyList<WhisperTab> whispers,
        float width,
        float height,
        float gap,
        ref TabStripResult result)
    {
        var scale = ImGuiHelpers.GlobalScale;

        // Im Spiel-Look stoßen die Tabs aneinander. Wie dort hat die Leiste an beiden Enden
        // ein leeres, rundes Stück; die Gespräche folgen ohne eigenen Trennstrich.
        var gameLook = Theme.GameLook;
        var between = gameLook ? 0 : 2 * scale;
        var cap = gameLook ? height : 0;
        var moreWidth = ImGui.CalcTextSize("+00").X + 34 * scale;

        // 13: der Trennstrich mit seinen Abständen.
        var room = width - 2 * cap - (gameLook || whispers.Count == 0 ? 0 : 13 * scale);

        // Erst die eigenen Tabs, dann die Gespräche; so zählen auch die Nummern in "visible".
        float[] WidthsWith(float side) =>
        [
            .. tabs.Select(tab => TabWidth(tab.DisplayName(), side) + between),
            .. whispers.Select(whisper => WhisperWidth(whisper.Label, side) + between),
        ];
        var padding = Padding;
        var widths = WidthsWith(padding);
        if (widths.Sum() > room)
        {
            padding = TightPadding;
            widths = WidthsWith(padding);
        }

        List<Row> all =
        [
            .. tabs.Select(tab => new Row(tab.Id, tab.DisplayName(), unreadOf(tab), false)),
            .. whispers.Select(whisper => new Row(whisper.Id, whisper.FullName, whisper.Unread, true)),
        ];
        var visible = TabOverflow.Visible(widths, room, moreWidth + gap, all.FindIndex(row => row.Id == activeId));
        var hidden = all.Where((_, index) => !visible.Contains(index)).ToList();
        var more = hidden.Count > 0 ? moreWidth + gap : 0;

        // Passt nicht einmal einer, wird sein Name gekürzt.
        if (visible.Count == 1)
            widths[visible[0]] = Math.Min(widths[visible[0]], Math.Max(height, room - more));

        // Im Spiel-Look nur so breit wie die Leiste, damit die Knöpfe gleich dahinter stehen.
        var stripWidth = width - more;
        if (gameLook)
            stripWidth = Math.Min(stripWidth, MathF.Ceiling(2 * cap + visible.Sum(index => widths[index])) + 1);

        using (ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero))
        {
            using var strip = ImRaii.Child(
                "##tabstrip",
                new Vector2(stripWidth, height),
                false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

            if (strip.Success)
            {
                // Die Leiste liegt unter den Tabs, ihre Länge steht aber erst danach fest.
                var draw = ImGui.GetWindowDrawList();
                if (gameLook)
                {
                    draw.ChannelsSplit(2);
                    draw.ChannelsSetCurrent(1);
                    ImGui.SetCursorPosX(ImGui.GetCursorPosX() + cap);
                }

                var start = ImGui.GetCursorScreenPos().X;
                var edges = new List<float>();
                for (var i = 0; i < visible.Count; i++)
                {
                    var index = visible[i];
                    var row = all[index];
                    if (i > 0)
                    {
                        var divided = !gameLook && row.IsTell && !all[visible[i - 1]].IsTell;
                        if (divided)
                            DrawDivider(height);

                        ImGui.SameLine(0, divided ? 6 * scale : between);
                        edges.Add(ImGui.GetCursorScreenPos().X);
                    }

                    var size = new Vector2(widths[index] - between, height);
                    if (row.IsTell)
                        DrawWhisper(whispers[index - tabs.Count], row.Id == activeId, size, padding, ref result);
                    else
                        DrawTab(row, row.Id == activeId, size, padding, ref result);
                }

                if (gameLook)
                {
                    var end = ImGui.GetItemRectMax().X;

                    // Auch die leeren Enden sind durch eine Fuge abgesetzt.
                    edges.Add(start);
                    edges.Add(end);
                    draw.ChannelsSetCurrent(0);
                    DrawBar(
                        new Vector2(start - cap, ImGui.GetItemRectMin().Y),
                        new Vector2(end + cap, ImGui.GetItemRectMax().Y),
                        edges);
                    draw.ChannelsMerge();
                }
            }
        }

        if (hidden.Count > 0)
        {
            ImGui.SameLine(0, gap);
            if (DrawMoreButton(hidden, new Vector2(moreWidth, height)))
                ImGui.OpenPopup(More);
        }

        var (picked, closed) = DrawList(More, hidden);
        if (picked != Guid.Empty)
            result = result with { ActiveId = picked };

        if (closed != Guid.Empty)
            result = result with { CloseId = closed };
    }

    /// <summary>Der Knopf des Messengers mit der Zahl der ungelesenen Nachrichten; er klappt die Gespräche aus.</summary>
    private static void DrawMessenger(IReadOnlyList<WhisperTab> conversations, float height, ref TabStripResult result)
    {
        var unread = conversations.Sum(conversation => conversation.Unread);
        var tooltip = unread > 0 ? $"{L.MessengerTitle}\n{L.Unread(unread)}" : L.MessengerTitle;
        if (DrawIconButton(
            "##messengerbutton", FontAwesomeIcon.Comments, height, unread > 0 || ImGui.IsPopupOpen(Messenger), tooltip))
        {
            ImGui.OpenPopup(Messenger);
        }

        if (unread > 0)
            DrawBadge(ImGui.GetItemRectMax() with { Y = ImGui.GetItemRectMin().Y }, unread);

        var (picked, closed) = DrawList(
            Messenger, [.. conversations.Select(whisper => new Row(whisper.Id, whisper.FullName, whisper.Unread, true))],
            L.NoConversations);
        result = result with { OpenId = picked };
        if (closed != Guid.Empty)
            result = result with { CloseId = closed };
    }

    /// <summary>Eine kleine Zahl in der Farbe des Flüsterns auf der oberen rechten Ecke eines Knopfs.</summary>
    private static void DrawBadge(Vector2 corner, int count)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var text = count > 9 ? "9+" : count.ToString();
        var size = ImGui.GetFontSize() * 0.72f;
        var width = ImGui.CalcTextSize(text).X * 0.72f;
        var radius = size / 2 + 0.5f * scale;
        var half = Math.Max(radius, width / 2 + 3 * scale);
        var center = new Vector2(corner.X - half + 2 * scale, corner.Y + radius - scale);
        var draw = ImGui.GetWindowDrawList();

        draw.AddRectFilled(
            center - new Vector2(half, radius), center + new Vector2(half, radius), Color(ChatColors.Get(ChatColor.Tell), 1f), radius);
        draw.AddText(
            ImGui.GetFont(), size, center - new Vector2(width, size) / 2, Color(new Vector4(0.08f, 0.05f, 0.10f, 1f), 1f), text);
    }

    /// <summary>Knopf mit der Zahl der übrigen Tabs und Gespräche; ein Punkt zeigt Ungelesenes darin.</summary>
    private static bool DrawMoreButton(IReadOnlyList<Row> hidden, Vector2 size)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var padding = 6 * scale;
        var unread = hidden.Sum(row => row.Unread);

        // In der Farbe des Flüsterns, wenn es nur darum geht oder jemand geflüstert hat.
        var onlyTells = hidden.All(row => row.IsTell);
        var accent = onlyTells || hidden.Any(row => row is { IsTell: true, Unread: > 0 })
            ? ChatColors.Get(ChatColor.Tell)
            : Theme.Gold;

        var clicked = ImGui.InvisibleButton("##morebutton", size);
        var hovered = ImGui.IsItemHovered();
        var isOn = ImGui.IsPopupOpen(More);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();

        if (Theme.GameLook)
            GameChrome.DrawBar(draw, min, max);

        if (hovered || isOn)
            draw.AddRectFilled(min, max, Color(accent, isOn ? 0.20f : 0.12f), Theme.GameLook ? size.Y / 2 : Theme.SmallRounding);

        var color = Color(unread > 0 || hovered || isOn ? accent : Theme.Idle, 1f);
        Theme.AddText(
            draw, min + new Vector2(padding, (size.Y - ImGui.GetTextLineHeight()) / 2), color, $"+{hidden.Count}");

        // Rechts vom Pfeil bleibt Platz für den Punkt.
        var arrow = new Vector2(max.X - 16 * scale, min.Y + size.Y / 2);
        draw.AddTriangleFilled(
            arrow + new Vector2(-4, -2) * scale, arrow + new Vector2(4, -2) * scale, arrow + new Vector2(0, 3) * scale, color);

        if (unread > 0)
            draw.AddCircleFilled(new Vector2(max.X - 5 * scale, min.Y + 6 * scale), 3 * scale, Color(accent, 1f));

        if (hovered)
        {
            using var tooltip = ImRaii.Tooltip();
            ImGui.TextUnformatted(onlyTells ? L.MoreTells(hidden.Count) : L.MoreTabs(hidden.Count));
            if (unread > 0)
                ImGui.TextUnformatted(L.Unread(unread));
        }

        return clicked;
    }

    /// <summary>
    /// Die ausgeklappten Tabs und Gespräche mit vollem Namen. Ein Klick öffnet eines. Gespräche
    /// schließt das Kreuz oder die mittlere Maustaste; die Liste bleibt dabei offen.
    /// </summary>
    /// <param name="empty">Was dasteht, wenn es keine Gespräche gibt; ohne Text klappt die Liste zu.</param>
    /// <returns>Was gewählt und welches Gespräch geschlossen wurde, sonst leer.</returns>
    private static (Guid Picked, Guid Closed) DrawList(string popupId, IReadOnlyList<Row> rows, string? empty = null)
    {
        var (picked, closed) = (Guid.Empty, Guid.Empty);
        var scale = ImGuiHelpers.GlobalScale;
        var rowHeight = ImGui.GetTextLineHeight() + 6 * scale;

        using var spacing = Theme.PushMenuSpacing();

        // Höchstens rund zehn Zeilen, darüber scrollt die Liste.
        ImGui.SetNextWindowSizeConstraints(
            Vector2.Zero, new Vector2(float.MaxValue, (rowHeight + ImGui.GetStyle().ItemSpacing.Y) * 10.5f));
        using var popup = ImRaii.Popup(popupId);
        if (!popup.Success)
            return default;

        // Durch Schließen oder ein breiteres Fenster passen wieder alle in die Leiste.
        if (rows.Count == 0)
        {
            if (empty is null)
                ImGui.CloseCurrentPopup();
            else
                ImGui.TextDisabled(empty);

            return default;
        }

        var tellColor = ChatColors.Get(ChatColor.Tell);
        var side = 26 * scale;
        var width = rows.Max(row => ImGui.CalcTextSize(row.Name).X) + side;

        foreach (var row in rows)
        {
            using var id = ImRaii.PushId(row.Id.ToString());
            var accent = row.IsTell ? tellColor : Theme.Gold;
            var clicked = ImGui.Selectable(
                "##row", false, ImGuiSelectableFlags.DontClosePopups, new Vector2(width, rowHeight));
            var hovered = ImGui.IsItemHovered();
            var min = ImGui.GetItemRectMin();
            var max = ImGui.GetItemRectMax();
            var overClose = row.IsTell && hovered && ImGui.GetIO().MousePos.X >= max.X - side;

            if ((row.IsTell && ImGui.IsItemClicked(ImGuiMouseButton.Middle)) || (clicked && overClose))
            {
                closed = row.Id;
            }
            else if (clicked)
            {
                picked = row.Id;
                ImGui.CloseCurrentPopup();
            }

            var draw = ImGui.GetWindowDrawList();
            var textTop = min.Y + (max.Y - min.Y - ImGui.GetTextLineHeight()) / 2;
            draw.AddText(
                new Vector2(min.X + 5 * scale, textTop),
                Color(row.Unread > 0 ? accent : Vector4.One, 1f),
                row.Name);

            // Wie in der Leiste derselbe Platz: ungelesen die Zahl, beim Zeigen das Kreuz.
            var center = new Vector2(max.X - side / 2, (min.Y + max.Y) / 2);
            if (hovered && row.IsTell)
            {
                DrawCross(draw, center, overClose);
            }
            else if (row.Unread > 0)
            {
                var count = row.Unread > 99 ? "99+" : row.Unread.ToString();
                draw.AddText(
                    new Vector2(center.X - ImGui.CalcTextSize(count).X / 2, textTop), Color(accent, 1f), count);
            }

            if (overClose)
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextUnformatted(L.CloseConversation);
            }
        }

        return (picked, closed);
    }

    private static void DrawCross(ImDrawListPtr draw, Vector2 center, bool highlighted)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var arm = 3 * scale;
        var color = Color(highlighted ? Theme.Gold : Theme.Muted, 1f);
        draw.AddLine(center - new Vector2(arm, arm), center + new Vector2(arm, arm), color, 1.5f * scale);
        draw.AddLine(center + new Vector2(-arm, arm), center + new Vector2(arm, -arm), color, 1.5f * scale);
    }

    private static float TabWidth(string name, float padding) => ImGui.CalcTextSize(name).X + 2 * padding;

    // Rechts neben dem Namen eines Gesprächs ist Platz für das Kreuz.
    private static float CloseWidth => 12 * ImGuiHelpers.GlobalScale;

    private static float WhisperWidth(string label, float padding) => TabWidth(label, padding) + CloseWidth;

    /// <summary>Der Name, zur Not mit Auslassungspunkten.</summary>
    private static string Shorten(string name, float width)
    {
        // Ein Hauch Spielraum: Die Breite ist aus derselben Länge berechnet.
        if (ImGui.CalcTextSize(name).X <= width + 0.5f)
            return name;

        var text = new StringInfo(name);
        for (var length = text.LengthInTextElements - 1; length > 0; length--)
        {
            var shortened = text.SubstringByTextElements(0, length).TrimEnd() + "…";
            if (ImGui.CalcTextSize(shortened).X <= width)
                return shortened;
        }

        return "…";
    }

    private static void DrawTab(Row tab, bool isActive, Vector2 size, float padding, ref TabStripResult result)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var name = Shorten(tab.Name, size.X - 2 * padding);
        var unread = tab.Unread;

        if (ImGui.InvisibleButton($"##{tab.Id}", size))
            result = result with { ActiveId = tab.Id };

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            result = result with { MenuRequested = true, MenuTabId = tab.Id };

        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();

        // Im Spiel-Look sind alle Namen gleich hell, den offenen zeigt nur der Punkt.
        var textColor = isActive && !Theme.GameLook ? Vector4.One : unread > 0 ? Theme.Gold : Theme.Idle;
        DrawFace(min, max, name, padding, isActive, hovered, Theme.Accent, textColor);

        // Ein Punkt statt einer Zahl im Namen: Die Tabs behalten ihre Breite. Im Spiel-Look
        // zeigt das schon die goldene Schrift; ein Punkt steht dort für den offenen Tab.
        if (unread > 0 && !Theme.GameLook)
            draw.AddCircleFilled(new Vector2(max.X - 4 * scale, min.Y + 5 * scale), 3 * scale, Color(Theme.Accent, 1f));

        if (hovered && (unread > 0 || name != tab.Name))
        {
            using var tooltip = ImRaii.Tooltip();
            if (name != tab.Name)
                ImGui.TextUnformatted(tab.Name);
            if (unread > 0)
                ImGui.TextUnformatted(L.Unread(unread));
        }
    }

    /// <summary>
    /// Hintergrund, Markierung und Name eines Tabs: sonst eine Fläche mit Unterstrich, im
    /// Spiel-Look wie dort ein Punkt vor dem Namen des offenen Tabs.
    /// </summary>
    private static void DrawFace(
        Vector2 min, Vector2 max, string label, float padding, bool isActive, bool hovered, Vector4 accent, Vector4 textColor)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var height = max.Y - min.Y;
        var draw = ImGui.GetWindowDrawList();

        if (Theme.GameLook)
        {
            if (hovered)
            {
                var inset = new Vector2(scale, 2 * scale);
                draw.AddRectFilled(min + inset, max - inset, Color(Vector4.One, 0.07f));
            }

            if (isActive)
                GameChrome.AddGlowDot(draw, new Vector2(min.X + padding * 0.42f, min.Y + height * 0.3f), 2.2f * scale);
        }
        else
        {
            if (isActive || hovered)
                draw.AddRectFilled(min, max, Color(accent, isActive ? 0.20f : 0.12f), Theme.SmallRounding);

            if (isActive)
            {
                draw.AddRectFilled(
                    new Vector2(min.X + padding, max.Y - 2 * scale),
                    new Vector2(max.X - padding, max.Y),
                    Color(accent, 1f));
            }
        }

        var textPosition = min + new Vector2(padding, (height - ImGui.GetTextLineHeight()) / 2);
        Theme.AddText(draw, textPosition, Color(textColor, 1f), label);
    }

    /// <summary>Spiel-Look: die Leiste hinter den Tabs mit Fugen dazwischen.</summary>
    /// <param name="edges">Wo ein Tab an den vorigen oder an ein leeres Ende stößt.</param>
    private static void DrawBar(Vector2 min, Vector2 max, IReadOnlyList<float> edges)
    {
        var draw = ImGui.GetWindowDrawList();
        GameChrome.DrawBar(draw, min, max);
        foreach (var x in edges)
            GameChrome.DrawGroove(draw, x, min.Y, max.Y);
    }

    private static void DrawDivider(float height)
    {
        var scale = ImGuiHelpers.GlobalScale;
        ImGui.SameLine(0, 6 * scale);

        var top = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(scale, height));
        ImGui.GetWindowDrawList().AddRectFilled(
            top + new Vector2(0, 4 * scale),
            top + new Vector2(scale, height - 4 * scale),
            Color(Theme.GameLook ? Theme.Idle : Theme.Muted, 0.7f));
    }

    /// <summary>
    /// Wie ein Tab, in der Farbe des Flüsterns. Rechts erscheint beim Zeigen ein
    /// Kreuz, auch die mittlere Maustaste schließt.
    /// </summary>
    private static void DrawWhisper(WhisperTab whisper, bool isActive, Vector2 size, float padding, ref TabStripResult result)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var closeWidth = CloseWidth;
        var tellColor = ChatColors.Get(ChatColor.Tell);

        var clicked = ImGui.InvisibleButton($"##{whisper.Id}", size);
        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();
        var overClose = hovered && ImGui.GetIO().MousePos.X >= max.X - closeWidth - padding / 2;

        if (clicked)
            result = overClose ? result with { CloseId = whisper.Id } : result with { ActiveId = whisper.Id };

        if (ImGui.IsItemClicked(ImGuiMouseButton.Middle))
            result = result with { CloseId = whisper.Id };

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            result = result with { MenuRequested = true, MenuTabId = whisper.Id };

        var textColor = isActive ? (Theme.GameLook ? tellColor : Vector4.One) : whisper.Unread > 0 ? tellColor : Theme.Idle;
        var label = Shorten(whisper.Label, size.X - 2 * padding - closeWidth);
        DrawFace(min, max, label, padding, isActive, hovered, tellColor, textColor);

        // Derselbe Platz: ungelesen ein Punkt, beim Zeigen oder im offenen Tab das Kreuz.
        var center = new Vector2(max.X - padding / 2 - closeWidth / 2, min.Y + size.Y / 2);
        if (whisper.Unread > 0 && !hovered)
        {
            draw.AddCircleFilled(center, 3 * scale, Color(tellColor, 1f));
        }
        else if (hovered || isActive)
        {
            DrawCross(draw, center, overClose);
        }

        if (hovered)
        {
            using var tooltip = ImRaii.Tooltip();
            ImGui.TextUnformatted(overClose ? L.CloseConversation : whisper.FullName);
            if (!overClose && whisper.Unread > 0)
                ImGui.TextUnformatted(L.Unread(whisper.Unread));
        }
    }

    /// <summary>Der Setzling, wie im Spiel; er leuchtet, solange man am Neulings-Chat teilnimmt.</summary>
    public static bool DrawNoviceButton(NoviceButton novice, float side)
    {
        var joined = novice == NoviceButton.Members;
        return DrawIconButton(
            "##novice", FontAwesomeIcon.Seedling, side, joined, joined ? L.NoviceMembers : L.JoinNoviceNetwork);
    }

    /// <summary>Quadratischer Knopf mit mittig gezeichnetem Symbol.</summary>
    public static bool DrawIconButton(string id, FontAwesomeIcon symbol, float side, bool isOn, string? tooltip)
    {
        var clicked = ImGui.InvisibleButton(id, new Vector2(side, side));
        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var draw = ImGui.GetWindowDrawList();

        if (Theme.GameLook)
        {
            // Runde Knöpfe wie Zahnrad und Kreuz neben den Tabs im Spiel.
            GameChrome.DrawRoundButton(draw, min + new Vector2(side / 2), side / 2 - 0.5f * ImGuiHelpers.GlobalScale, hovered, isOn);
        }
        else if (hovered || isOn)
        {
            draw.AddRectFilled(min, ImGui.GetItemRectMax(), Color(Theme.Accent, 0.20f), Theme.SmallRounding);
        }

        if (hovered && tooltip is not null)
        {
            using var hint = ImRaii.Tooltip();
            ImGui.TextUnformatted(tooltip);
        }

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = symbol.ToIconString();
            var position = min + (new Vector2(side, side) - ImGui.CalcTextSize(icon)) / 2;
            var color = Theme.GameLook
                ? isOn ? GameChrome.GlowCore : hovered ? Vector4.One : Theme.Idle
                : isOn || hovered ? Theme.Gold : Theme.Idle;
            draw.AddText(position, Color(color, 1f), icon);
        }

        return clicked;
    }

    private static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });
}
