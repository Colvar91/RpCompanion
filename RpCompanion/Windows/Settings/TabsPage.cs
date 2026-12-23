using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Einstellungsseite: Tabs anlegen, umbenennen, sortieren, löschen und ihre Kanäle wählen.</summary>
public sealed class TabsPage
{
    private static readonly (Func<string> Label, Func<ChatTab> Create)[] Presets =
    [
        (() => L.EmptyTab, ChatTab.Empty),
        (() => L.GroupRoleplay, ChatTab.Roleplay),
        (() => L.Party, ChatTab.Group),
        (() => L.PresetName(TabPreset.Tell), ChatTab.Tell),
        (() => L.GroupCommunity, ChatTab.Community),
        (() => L.AllChannels, ChatTab.All),
        (() => L.PresetName(TabPreset.System), ChatTab.SystemMessages),
    ];

    private static readonly (Func<string> Title, (ChatChannelKind Kind, Func<string> Label)[] Channels)[] Groups =
    [
        (() => L.GroupRoleplay,
        [
            (ChatChannelKind.Say, () => L.Say),
            (ChatChannelKind.Yell, () => L.Yell),
            (ChatChannelKind.Shout, () => L.Shout),
            (ChatChannelKind.CustomEmote, () => L.CustomEmotes),
            (ChatChannelKind.StandardEmote, () => L.GameEmotes),
        ]),
        (() => L.GroupPartyAndPrivate,
        [
            (ChatChannelKind.Party, () => L.Party),
            (ChatChannelKind.Alliance, () => L.Alliance),
            (ChatChannelKind.PvpTeam, () => L.PvpTeam),
            (ChatChannelKind.Tell, () => L.Tell),
        ]),
        (() => L.GroupCommunity,
        [
            (ChatChannelKind.FreeCompany, () => L.FreeCompany),
            (ChatChannelKind.NoviceNetwork, () => L.NoviceNetwork),
        ]),
        (() => L.GroupOther,
        [
            (ChatChannelKind.Echo, () => L.Echo),
            .. ChatChannels.GameMessages.Select(kind => (kind, (Func<string>)(() => ChatChannels.LabelOf(kind)))),
        ]),
    ];

    private readonly Configuration configuration;
    private readonly Action save;
    private readonly ChatFonts fonts;

    private Guid selectedId;

    // Während man am Regler zieht; gilt erst beim Loslassen.
    private int? draggedSize;

    // Der Tab, den man gerade in der Liste verschiebt.
    private Guid? dragged;

    public TabsPage(Configuration configuration, Action save, ChatFonts fonts)
    {
        this.configuration = configuration;
        this.save = save;
        this.fonts = fonts;
    }

    /// <summary>Womit die Suche hierher findet.</summary>
    public static string[] Keywords =>
    [
        L.PageTabs, L.TabName, L.WritesTo, L.FontSize, L.MessageGap, L.CountUnread, L.RpColorsInTab, L.ShownChannels,
        .. Groups.SelectMany(group => group.Channels).Select(channel => channel.Label()),
        L.Linkshells, L.CrossWorldLinkshells,
    ];

    public void Select(Guid tabId) => selectedId = tabId;

    public void Add(ChatTab tab)
    {
        configuration.Tabs.Add(tab);
        save();
        Select(tab.Id);
    }

    public void Draw(SettingsUi ui)
    {
        configuration.EnsureTabs();
        var selected = configuration.Tabs.FirstOrDefault(tab => tab.Id == selectedId)
            ?? configuration.Tabs[0];
        selectedId = selected.Id;

        using (var list = ImRaii.Child("##list", new Vector2(158 * ImGuiHelpers.GlobalScale, 0), false, ImGuiWindowFlags.NoBackground))
        {
            if (list.Success)
            {
                DrawList(ui, selected);
                SettingsUi.FadeEdges();
            }
        }

        ImGui.SameLine(0, 10 * ImGuiHelpers.GlobalScale);

        using var details = ImRaii.Child("##details", Vector2.Zero, false, ImGuiWindowFlags.NoBackground);
        if (details.Success)
        {
            // Eigene ID je Tab, damit Eingabefelder nicht den Text eines anderen behalten.
            using var id = ImRaii.PushId(selected.Id.ToString());
            DrawDetails(ui, selected);
            SettingsUi.FadeEdges();
        }
    }

    /// <summary>Alle Tabs untereinander; mit der Maus lassen sie sich verschieben.</summary>
    private void DrawList(SettingsUi ui, ChatTab selected)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var tabs = configuration.Tabs;
        var margin = 4 * scale;
        var start = ImGui.GetCursorPos() + new Vector2(margin);
        var width = ImGui.GetContentRegionAvail().X - 2 * margin;
        var size = new Vector2(width, ImGui.GetTextLineHeight() * 2 + 15 * scale);
        var step = size.Y + 6 * scale;
        var origin = ImGui.GetCursorScreenPos() + new Vector2(margin);

        // Der gezogene Tab liegt über den anderen.
        foreach (var tab in tabs.OrderBy(tab => tab.Id == dragged).ToList())
        {
            using var id = ImRaii.PushId(tab.Id.ToString());
            var index = tabs.IndexOf(tab);
            ImGui.SetCursorPos(start + new Vector2(0, index * step));
            if (ImGui.InvisibleButton("##tab", size))
                selectedId = tab.Id;

            var hovered = ImGui.IsItemHovered();
            var held = ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left);
            if (held)
            {
                // Über die Mitte des Nachbarn gezogen, tauschen beide den Platz.
                selectedId = tab.Id;
                dragged = tab.Id;
                var place = (int)MathF.Floor((ImGui.GetMousePos().Y - origin.Y) / step);
                Move(index, Math.Clamp(place, 0, tabs.Count - 1));
                ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            }
            else if (dragged == tab.Id)
            {
                dragged = null;
                save();
            }
            else if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            // Die Kacheln gleiten an ihren neuen Platz.
            var y = ui.Motion.To(ImGui.GetID("y"), index * step, 16f);
            DrawTab(ui, tab, origin + new Vector2(0, y), size, tab.Id == selected.Id, hovered, held);
        }

        ImGui.SetCursorPos(start + new Vector2(0, tabs.Count * step + 2 * scale));
        if (ui.Button(L.NewTab, FontAwesomeIcon.Plus))
            ImGui.OpenPopup("##presets");

        if (tabs.Count > 1)
        {
            var hint = ImGui.GetCursorScreenPos() + new Vector2(margin, 4 * scale);
            SettingsUi.Text(hint, Theme.Muted with { W = 0.7f }, L.DragTab, width);
            ImGui.Dummy(new Vector2(width, ImGui.CalcTextSize(L.DragTab, false, width).Y + 6 * scale));
        }

        using var popup = ImRaii.Popup("##presets");
        if (!popup.Success)
            return;

        foreach (var (label, create) in Presets)
        {
            if (ImGui.Selectable(label()))
                Add(create());
        }
    }

    private static void DrawTab(
        SettingsUi ui, ChatTab tab, Vector2 min, Vector2 size, bool selected, bool hovered, bool held)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var on = ui.Motion.To(ImGui.GetID("on"), selected);
        var hover = ui.Motion.To(ImGui.GetID("hover"), hovered);
        var lift = ui.Motion.To(ImGui.GetID("lift"), held);
        var rounding = 9 * scale;
        min += new Vector2(3, -2) * scale * lift;

        SettingsUi.Glow(draw, min, min + size, rounding, Theme.Accent, 0.16f * on + 0.25f * lift);
        SettingsUi.Gradient(
            draw, min, min + size, rounding,
            Vector4.Lerp(new Vector4(0.13f, 0.12f, 0.18f, 1f), new Vector4(0.50f, 0.27f, 0.16f, 1f), on),
            Vector4.Lerp(new Vector4(0.11f, 0.10f, 0.155f, 1f), new Vector4(0.27f, 0.17f, 0.18f, 1f), on), horizontal: true);
        draw.AddRect(
            min, min + size, SettingsUi.Color(Vector4.Lerp(Theme.Gold with { W = 0.10f + 0.2f * hover }, Theme.Accent, on)),
            rounding, ImDrawFlags.None, scale);

        // Lange Namen enden am Rand der Kachel.
        draw.PushClipRect(min, min + size - new Vector2(8 * scale, 0), true);
        var text = min + new Vector2(12 * scale, 6 * scale);
        SettingsUi.Text(text, Vector4.Lerp(Vector4.One with { W = 0.88f }, Vector4.One, on), tab.DisplayName());
        SettingsUi.Text(
            text + new Vector2(0, ImGui.GetTextLineHeight() + 2 * scale), Vector4.Lerp(Theme.Muted, Theme.Gold, on),
            L.ChannelCount(tab.Channels.Count));
        draw.PopClipRect();
    }

    private void DrawDetails(SettingsUi ui, ChatTab tab)
    {
        using (ui.BeginCard(FontAwesomeIcon.Tag, L.TabHeading))
        {
            ui.TextField(L.TabName, tab.Preset == TabPreset.None ? tab.Name : tab.DisplayName(), 64, tab.Rename);
            DrawSendChannel(ui, tab);
            DrawFontSize(ui, tab);

            // Gleich im Chat zu sehen; gespeichert wird erst beim Loslassen.
            var gap = tab.ValidMessageGap();
            if (ui.Slider(L.MessageGap, ref gap, 0, ChatTab.MaxMessageGap, "%d px", L.MessageGapHint))
                tab.MessageGap = gap;

            ui.Toggle(L.CountUnread, tab.ShowUnread, v => tab.ShowUnread = v);
            ui.Toggle(L.RpColorsInTab, tab.RpColors, v => tab.RpColors = v);
        }

        DrawChannels(ui, tab);

        // Der letzte Tab bleibt; Strg verhindert versehentliches Löschen.
        if (ui.Button(
                L.Delete, FontAwesomeIcon.TrashAlt, enabled: configuration.Tabs.Count > 1 && ImGui.GetIO().KeyCtrl))
        {
            configuration.Tabs.Remove(tab);
            save();
        }
    }

    private void Move(int from, int to)
    {
        if (from == to)
            return;

        var tab = configuration.Tabs[from];
        configuration.Tabs.RemoveAt(from);
        configuration.Tabs.Insert(to, tab);
    }

    private static void DrawSendChannel(SettingsUi ui, ChatTab tab) => ui.Combo(
        L.WritesTo,
        tab.SendCommand.Length == 0 ? L.GameChannel : SendChannels.LabelFor(tab.SendCommand),
        SendChannels.All
            .Select(channel => ($"{channel.Label}  ({channel.Command})", channel.Command))
            .Prepend((L.GameChannel, string.Empty))
            .Select(entry => (entry.Item1, tab.SendCommand == entry.Item2, (Action)(() => tab.SendCommand = entry.Item2))));

    private void DrawFontSize(SettingsUi ui, ChatTab tab)
    {
        var size = draggedSize ?? (tab.FontSize == 0 ? fonts.DefaultSize : tab.FontSize);
        if (ui.Slider(L.FontSize, ref size, ChatFonts.MinSize, ChatFonts.MaxSize, "%d px"))
            draggedSize = size;

        // Erst beim Loslassen: Jede Größe wird eigens geladen.
        if (draggedSize is { } chosen && !ImGui.IsAnyItemActive())
        {
            draggedSize = null;
            if (chosen != tab.FontSize)
            {
                tab.FontSize = chosen;
                save();
            }
        }

        using var more = ui.BeginReveal("size", tab.FontSize != 0);
        if (!more.Visible)
            return;

        ui.PlaceButton();
        if (ui.Button(L.DefaultSize, FontAwesomeIcon.Undo))
        {
            tab.FontSize = 0;
            save();
        }

        ui.AfterButton();
    }

    private void DrawChannels(SettingsUi ui, ChatTab tab)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Filter, L.ShownChannels);
        if (!ui.Shows())
            return;

        ui.PlaceButton();
        if (ui.Button(L.SelectAll, FontAwesomeIcon.CheckDouble))
        {
            tab.Channels.UnionWith(Enum.GetValues<ChatChannelKind>());
            save();
        }

        ImGui.SameLine(0, 8 * ImGuiHelpers.GlobalScale);
        if (ui.Button(L.SelectNone, FontAwesomeIcon.Times))
        {
            tab.Channels.Clear();
            save();
        }

        ui.AfterButton();

        foreach (var (title, channels) in Groups)
            DrawGroup(ui, tab, title(), [.. channels.Select(channel => (channel.Kind, channel.Label()))]);

        DrawGroup(ui, tab, L.Linkshells, Numbered(ChatChannelKind.Ls1));
        DrawGroup(ui, tab, L.CrossWorldLinkshells, Numbered(ChatChannelKind.Cwls1));

        static (ChatChannelKind, string)[] Numbered(ChatChannelKind first) =>
            [.. Enumerable.Range(0, 8).Select(i => (first + i, $"{i + 1}"))];
    }

    private void DrawGroup(SettingsUi ui, ChatTab tab, string title, (ChatChannelKind Kind, string Label)[] channels)
    {
        ui.Label(title);
        var clicked = ui.Chips(
            title,
            [
                .. channels.Select(channel => new Chip(
                    channel.Label, tab.Channels.Contains(channel.Kind), ChatColors.Get(ChatPalette.ForChannel(channel.Kind)))),
            ]);
        if (clicked < 0)
            return;

        if (!tab.Channels.Remove(channels[clicked].Kind))
            tab.Channels.Add(channels[clicked].Kind);
        save();
    }
}
