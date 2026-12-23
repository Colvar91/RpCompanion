using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows.Settings;

/// <summary>Alle Farben des Chats, nach Bereichen sortiert.</summary>
public sealed class ColorsPage(Configuration configuration, Action save)
{
    /// <param name="Hint">Was gilt, solange man nichts wählt.</param>
    /// <param name="Numbered">Zuerst eine Farbe für alle, dann je eine für 1 bis 8.</param>
    private sealed record Group(
        FontAwesomeIcon Icon, Func<string> Title, ChatColor[] Colors, Func<string>? Hint = null, bool Numbered = false);

    private static readonly Group[] Groups =
    [
        new(FontAwesomeIcon.TheaterMasks, () => L.SpeechColorsHeading,
            [ChatColor.Speech, ChatColor.Emote, ChatColor.GameEmote, ChatColor.Yell, ChatColor.Shout]),
        new(FontAwesomeIcon.Users, () => L.ChannelColorsHeading,
            [
                ChatColor.Tell, ChatColor.Party, ChatColor.Alliance, ChatColor.PvpTeam,
                ChatColor.FreeCompany, ChatColor.NoviceNetwork,
            ]),
        new(FontAwesomeIcon.Link, () => L.Linkshells,
            [ChatColor.Linkshell, .. Eight(ChatColor.Ls1)], () => L.LinkshellColorsHint, Numbered: true),
        new(FontAwesomeIcon.Globe, () => L.CrossWorldLinkshells,
            [ChatColor.CrossWorldLinkshell, .. Eight(ChatColor.Cwls1)], Numbered: true),
        new(FontAwesomeIcon.Asterisk, () => L.MarkerColorsHeading,
            [ChatColor.MarkerStar, ChatColor.MarkerAngle, ChatColor.MarkerSquare, ChatColor.MarkerQuote],
            () => L.MarkerColorsHint),
        new(FontAwesomeIcon.Cog, () => L.GameColorsHeading,
            [
                ChatColor.System, ChatColor.Error, ChatColor.CompanyNotice, ChatColor.NoviceNotice,
                ChatColor.Loot, ChatColor.Experience, ChatColor.Crafting, ChatColor.Npc,
                ChatColor.Dice, ChatColor.Echo, ChatColor.Retainer, ChatColor.PartyFinder,
                ChatColor.Signs, ChatColor.Alarm, ChatColor.Orchestrion, ChatColor.MessageBook,
                ChatColor.Glamour, ChatColor.Other,
            ],
            () => L.GameColorsHint),
        new(FontAwesomeIcon.FistRaised, () => L.BattleColorsHeading,
            [
                ChatColor.Damage, ChatColor.Miss, ChatColor.BattleAction, ChatColor.BattleItem,
                ChatColor.Healing, ChatColor.Buff, ChatColor.Debuff, ChatColor.BattleSystem,
            ]),
    ];

    private static IEnumerable<ChatColor> Eight(ChatColor first) => Enumerable.Range(0, 8).Select(i => first + i);

    /// <summary>Jede Farbe steht in genau einem Bereich; das prüfen die Tests.</summary>
    public static IEnumerable<ChatColor> Shown => Groups.SelectMany(group => group.Colors);

    // Beim Ziehen in der Farbauswahl ändert sich der Wert ständig; gespeichert wird beim Loslassen.
    private bool changed;

    public void Draw(SettingsUi ui)
    {
        foreach (var group in Groups)
        {
            var title = group.Title();
            using var card = ui.BeginCard(group.Icon, title);
            var visible = group.Colors.Where(color => ui.Shows(L.ColorName(color), title, L.ColorsHeading)).ToList();
            if (visible.Count == 0)
                continue;

            // Unter der Überschrift genügt die Nummer, in den Treffern der Suche stünde sie allein.
            if (group.Numbered && !ui.Searching)
                DrawGrid(ui, visible, 3, color => color == group.Colors[0] ? L.AllOfThem : $"{color - group.Colors[1] + 1}");
            else
                DrawGrid(ui, visible, ui.Width >= 400 * ImGuiHelpers.GlobalScale ? 2 : 1, L.ColorName);

            if (group.Hint is not null && !ui.Searching)
                ui.Note(group.Hint());
        }

        if (!ui.Searching)
        {
            if (ui.Button(L.ResetAllColors, FontAwesomeIcon.Undo, enabled: configuration.Colors.Count > 0))
            {
                configuration.Colors.Clear();
                changed = true;
            }
        }

        if (changed && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            changed = false;
            save();
        }
    }

    private void DrawGrid(SettingsUi ui, List<ChatColor> colors, int columns, Func<ChatColor, string> label)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var rows = (colors.Count + columns - 1) / columns;
        var gap = 6 * scale;
        var size = new Vector2((ui.Width - gap * (columns - 1)) / columns, 36 * scale);
        var min = ui.Canvas(rows * size.Y + (rows - 1) * gap);
        var after = ImGui.GetCursorScreenPos();

        for (var i = 0; i < colors.Count; i++)
        {
            using var id = ImRaii.PushId((int)colors[i]);
            DrawColor(
                ui, colors[i], label(colors[i]),
                min + new Vector2(i % columns * (size.X + gap), i / columns * (size.Y + gap)), size);
        }

        ImGui.SetCursorScreenPos(after);
    }

    private void DrawColor(SettingsUi ui, ChatColor key, string label, Vector2 min, Vector2 size)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var color = ChatColors.Get(key);
        var chosen = configuration.Colors.ContainsKey(key);
        var side = 26 * scale;

        // Zuerst der kleine Knopf zum Zurücksetzen: Er liegt auf der Kachel und geht vor.
        var reset = false;
        var overReset = false;
        var corner = min + new Vector2(size.X - side - 5 * scale, (size.Y - side) / 2);
        if (chosen)
        {
            ImGui.SetCursorScreenPos(corner);
            reset = ImGui.InvisibleButton("##reset", new Vector2(side));
            overReset = ImGui.IsItemHovered();
            if (overReset)
                Theme.Tooltip(L.Reset);
        }

        ImGui.SetCursorScreenPos(min);
        if (ImGui.InvisibleButton("##color", size))
            ImGui.OpenPopup("##picker");

        var hovered = ImGui.IsItemHovered();
        if (hovered || overReset)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        var hover = ui.Motion.To(ImGui.GetID("hover"), hovered || ImGui.IsPopupOpen("##picker"));
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, min + size, SettingsUi.Color(Vector4.One, 0.025f + 0.045f * hover), 8 * scale);
        draw.AddRect(
            min, min + size, SettingsUi.Color(Vector4.Lerp(Theme.Gold with { W = 0.08f }, color with { W = 0.65f }, hover)),
            8 * scale, ImDrawFlags.None, scale);

        var center = min + new Vector2(20 * scale, size.Y / 2);
        var radius = (8.5f + 1.5f * hover) * scale;
        draw.AddCircleFilled(center, radius + 4 * scale, SettingsUi.Color(color, 0.16f + 0.14f * hover));
        draw.AddCircleFilled(center, radius, SettingsUi.Color(color));

        // Ein langer Name endet vor dem Knopf zum Zurücksetzen.
        draw.PushClipRect(min, new Vector2(chosen ? corner.X : min.X + size.X - 6 * scale, min.Y + size.Y), true);
        SettingsUi.Text(
            new Vector2(min.X + 40 * scale, min.Y + (size.Y - ImGui.GetTextLineHeight()) / 2), color, label);
        draw.PopClipRect();

        if (chosen)
        {
            var over = ui.Motion.To(ImGui.GetID("reset"), overReset);
            draw.AddCircleFilled(corner + new Vector2(side / 2), side / 2, SettingsUi.Color(Theme.Accent, 0.55f * over));
            SettingsUi.Icon(
                corner + new Vector2(side / 2), FontAwesomeIcon.Undo, Vector4.Lerp(Theme.Muted, Vector4.One, over), 0.75f);
        }

        if (reset)
        {
            configuration.Colors.Remove(key);
            changed = true;
        }

        DrawPicker(key, color);
    }

    private void DrawPicker(ChatColor key, Vector4 color)
    {
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(8, 6) * ImGuiHelpers.GlobalScale);
        using var popup = ImRaii.Popup("##picker");
        if (!popup.Success)
            return;

        ImGui.TextColored(color, L.ColorName(key));
        ImGui.SetNextItemWidth(220 * ImGuiHelpers.GlobalScale);
        if (ImGui.ColorPicker4(
                "##color", ref color, ImGuiColorEditFlags.NoAlpha | ImGuiColorEditFlags.NoSidePreview | ImGuiColorEditFlags.NoLabel))
        {
            configuration.Colors[key] = color;
            changed = true;
        }
    }
}
