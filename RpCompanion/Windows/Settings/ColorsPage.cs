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
    private static readonly (FontAwesomeIcon Icon, Func<string> Title, ChatColor[] Colors)[] Groups =
    [
        (FontAwesomeIcon.TheaterMasks, () => L.SpeechColorsHeading,
            [ChatColor.Speech, ChatColor.Emote, ChatColor.Yell, ChatColor.Shout]),
        (FontAwesomeIcon.Users, () => L.ChannelColorsHeading,
            [ChatColor.Party, ChatColor.Tell, ChatColor.FreeCompany, ChatColor.Linkshell, ChatColor.System]),
        (FontAwesomeIcon.Asterisk, () => L.MarkerColorsHeading,
            [ChatColor.MarkerStar, ChatColor.MarkerAngle, ChatColor.MarkerSquare, ChatColor.MarkerQuote]),
        (FontAwesomeIcon.FistRaised, () => L.BattleColorsHeading,
            [
                ChatColor.Damage, ChatColor.Miss, ChatColor.BattleAction, ChatColor.BattleItem,
                ChatColor.Healing, ChatColor.Buff, ChatColor.Debuff,
            ]),
    ];

    /// <summary>Jede Farbe steht in genau einem Bereich; das prüfen die Tests.</summary>
    public static IEnumerable<ChatColor> Shown => Groups.SelectMany(group => group.Colors);

    // Beim Ziehen in der Farbauswahl ändert sich der Wert ständig; gespeichert wird beim Loslassen.
    private bool changed;

    public void Draw(SettingsUi ui)
    {
        foreach (var (icon, title, colors) in Groups)
        {
            using var card = ui.BeginCard(icon, title());
            var visible = colors.Where(color => ui.Shows(L.ColorName(color), title(), L.ColorsHeading)).ToList();
            if (visible.Count == 0)
                continue;

            DrawGrid(ui, visible);
            if (colors.Contains(ChatColor.MarkerStar) && !ui.Searching)
                ui.Note(L.MarkerColorsHint);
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

    private void DrawGrid(SettingsUi ui, List<ChatColor> colors)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var columns = ui.Width >= 400 * scale ? 2 : 1;
        var rows = (colors.Count + columns - 1) / columns;
        var gap = 6 * scale;
        var size = new Vector2((ui.Width - gap * (columns - 1)) / columns, 36 * scale);
        var min = ui.Canvas(rows * size.Y + (rows - 1) * gap);
        var after = ImGui.GetCursorScreenPos();

        for (var i = 0; i < colors.Count; i++)
        {
            using var id = ImRaii.PushId((int)colors[i]);
            DrawColor(ui, colors[i], min + new Vector2(i % columns * (size.X + gap), i / columns * (size.Y + gap)), size);
        }

        ImGui.SetCursorScreenPos(after);
    }

    private void DrawColor(SettingsUi ui, ChatColor key, Vector2 min, Vector2 size)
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
        SettingsUi.Text(
            new Vector2(min.X + 40 * scale, min.Y + (size.Y - ImGui.GetTextLineHeight()) / 2), color, L.ColorName(key));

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
