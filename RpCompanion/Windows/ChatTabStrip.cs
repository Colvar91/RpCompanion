using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <param name="ActiveId">Der nach diesem Frame gewählte Tab.</param>
/// <param name="MenuRequested">Rechtsklick auf einen Tab: Menü öffnen.</param>
/// <param name="MenuTabId">Auf welchen Tab sich das Menü bezieht.</param>
/// <param name="SettingsRequested">Zahnrad: Einstellungen öffnen.</param>
public readonly record struct TabStripResult(
    Guid ActiveId,
    bool MenuRequested,
    Guid MenuTabId,
    bool SettingsRequested);

/// <summary>
/// Schlanke Tab-Leiste: so breit wie die Namen, der aktive Tab unterstrichen,
/// Ungelesenes als Punkt, rechts das Zahnrad. Passen nicht alle hin, scrollt
/// das Mausrad.
/// </summary>
public static class ChatTabStrip
{
    public static TabStripResult Draw(IReadOnlyList<ChatTab> tabs, Guid activeId, Func<ChatTab, int> unreadOf)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var height = ImGui.GetTextLineHeight() + 9 * scale;
        var gap = 4 * scale;
        var width = ImGui.GetContentRegionAvail().X;
        var result = new TabStripResult(activeId, false, activeId, false);

        using (ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero))
        {
            using var strip = ImRaii.Child(
                "##tabstrip",
                new Vector2(width - height - gap, height),
                false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

            if (strip.Success)
            {
                var wheel = ImGui.GetIO().MouseWheel;
                if (wheel != 0 && ImGui.IsWindowHovered())
                    ImGui.SetScrollX(ImGui.GetScrollX() - wheel * 40 * scale);

                for (var i = 0; i < tabs.Count; i++)
                {
                    if (i > 0)
                        ImGui.SameLine(0, 2 * scale);

                    DrawTab(tabs[i], tabs[i].Id == activeId, unreadOf(tabs[i]), height, ref result);
                }
            }
        }

        ImGui.SameLine(0, gap);
        if (DrawGear(height))
            result = result with { SettingsRequested = true };

        ImGui.Separator();
        return result;
    }

    private static void DrawTab(ChatTab tab, bool isActive, int unread, float height, ref TabStripResult result)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var padding = 7 * scale;
        var name = string.IsNullOrWhiteSpace(tab.Name) ? "Tab" : tab.Name;
        var size = new Vector2(ImGui.CalcTextSize(name).X + padding * 2, height);

        if (ImGui.InvisibleButton($"##{tab.Id}", size))
            result = result with { ActiveId = tab.Id };

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            result = result with { MenuRequested = true, MenuTabId = tab.Id };

        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();

        if (isActive || hovered)
            draw.AddRectFilled(min, max, Color(Theme.Accent, isActive ? 0.20f : 0.12f), 4 * scale);

        if (isActive)
        {
            draw.AddRectFilled(
                new Vector2(min.X + padding, max.Y - 2 * scale),
                new Vector2(max.X - padding, max.Y),
                Color(Theme.Accent, 1f));
        }

        var textColor = isActive ? ChatColors.Speech : unread > 0 ? Theme.Gold : Theme.Muted;
        var textPosition = min + new Vector2(padding, (height - ImGui.GetTextLineHeight()) / 2);
        draw.AddText(textPosition, Color(textColor, 1f), name);

        // Ein Punkt statt einer Zahl im Namen: Die Tabs behalten ihre Breite.
        if (unread > 0)
        {
            draw.AddCircleFilled(new Vector2(max.X - 4 * scale, min.Y + 5 * scale), 3 * scale, Color(Theme.Accent, 1f));

            if (hovered)
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextUnformatted($"{unread} ungelesen");
            }
        }
    }

    /// <summary>Quadratischer Knopf mit mittig gezeichnetem Zahnrad.</summary>
    private static bool DrawGear(float side)
    {
        var clicked = ImGui.InvisibleButton("##gear", new Vector2(side, side));
        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var draw = ImGui.GetWindowDrawList();

        if (hovered)
            draw.AddRectFilled(min, ImGui.GetItemRectMax(), Color(Theme.Accent, 0.20f), 4 * ImGuiHelpers.GlobalScale);

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = FontAwesomeIcon.Cog.ToIconString();
            var position = min + (new Vector2(side, side) - ImGui.CalcTextSize(icon)) / 2;
            draw.AddText(position, Color(hovered ? Theme.Gold : Theme.Muted, 1f), icon);
        }

        return clicked;
    }

    private static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });
}
