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
/// <param name="SceneToggled">Auge: zwischen "alle" und "nur die Szene" wechseln.</param>
public readonly record struct TabStripResult(
    Guid ActiveId,
    bool MenuRequested,
    Guid MenuTabId,
    bool SettingsRequested,
    Guid CloseId,
    bool SceneToggled = false,
    bool NamesToggled = false,
    bool SnooperToggled = false);

/// <summary>
/// Schlanke Tab-Leiste: so breit wie die Namen, der aktive Tab unterstrichen,
/// Ungelesenes als Punkt, rechts das Zahnrad. Hinter einem Trennstrich stehen die
/// Flüstergespräche. Passen nicht alle hin, scrollt das Mausrad.
/// </summary>
public static class ChatTabStrip
{
    public static TabStripResult Draw(
        IReadOnlyList<ChatTab> tabs,
        Guid activeId,
        Func<ChatTab, int> unreadOf,
        IReadOnlyList<WhisperTab> whispers,
        Scene scene,
        bool namesHidden = false,
        bool snooperOpen = false)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var height = ImGui.GetTextLineHeight() + 9 * scale;
        var gap = 4 * scale;
        var width = ImGui.GetContentRegionAvail().X;
        var result = new TabStripResult(activeId, false, activeId, false, Guid.Empty);

        using (ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero))
        {
            using var strip = ImRaii.Child(
                "##tabstrip",
                new Vector2(width - (height + gap) * (2 + (scene.Count > 0 ? 1 : 0) + (namesHidden ? 1 : 0)), height),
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

                if (whispers.Count > 0)
                    DrawDivider(height);

                for (var i = 0; i < whispers.Count; i++)
                {
                    ImGui.SameLine(0, i == 0 ? 6 * scale : 2 * scale);
                    DrawWhisper(whispers[i], whispers[i].Id == activeId, height, ref result);
                }
            }
        }

        if (scene.Count > 0)
        {
            ImGui.SameLine(0, gap);
            var tooltip = scene.OnlyScene ? L.ShowEveryone : L.OnlyScene(scene.Count);
            if (DrawIconButton("##scene", FontAwesomeIcon.Eye, height, scene.OnlyScene, tooltip))
                result = result with { SceneToggled = true };
        }

        // Solange Namen verborgen sind, soll man das sehen und mit einem Klick beenden können.
        if (namesHidden)
        {
            ImGui.SameLine(0, gap);
            if (DrawIconButton("##names", FontAwesomeIcon.UserSecret, height, true, L.NamesHidden))
                result = result with { NamesToggled = true };
        }

        ImGui.SameLine(0, gap);
        if (DrawIconButton("##snooper", FontAwesomeIcon.Binoculars, height, snooperOpen, L.SnooperButton))
            result = result with { SnooperToggled = true };

        ImGui.SameLine(0, gap);
        if (DrawIconButton("##gear", FontAwesomeIcon.Cog, height, false, null))
            result = result with { SettingsRequested = true };

        ImGui.Separator();
        return result;
    }

    private static void DrawTab(ChatTab tab, bool isActive, int unread, float height, ref TabStripResult result)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var padding = 7 * scale;
        var name = tab.DisplayName();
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

        var textColor = isActive ? Vector4.One : unread > 0 ? Theme.Gold : Theme.Muted;
        var textPosition = min + new Vector2(padding, (height - ImGui.GetTextLineHeight()) / 2);
        draw.AddText(textPosition, Color(textColor, 1f), name);

        // Ein Punkt statt einer Zahl im Namen: Die Tabs behalten ihre Breite.
        if (unread > 0)
        {
            draw.AddCircleFilled(new Vector2(max.X - 4 * scale, min.Y + 5 * scale), 3 * scale, Color(Theme.Accent, 1f));

            if (hovered)
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextUnformatted(L.Unread(unread));
            }
        }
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
            Color(Theme.Muted, 0.7f));
    }

    /// <summary>
    /// Wie ein Tab, in der Farbe des Flüsterns. Rechts erscheint beim Zeigen ein
    /// Kreuz, auch die mittlere Maustaste schließt.
    /// </summary>
    private static void DrawWhisper(WhisperTab whisper, bool isActive, float height, ref TabStripResult result)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var padding = 7 * scale;
        var closeWidth = 12 * scale;
        var size = new Vector2(ImGui.CalcTextSize(whisper.Label).X + padding * 2 + closeWidth, height);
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

        if (isActive || hovered)
            draw.AddRectFilled(min, max, Color(tellColor, isActive ? 0.20f : 0.12f), 4 * scale);

        if (isActive)
        {
            draw.AddRectFilled(
                new Vector2(min.X + padding, max.Y - 2 * scale),
                new Vector2(max.X - padding, max.Y),
                Color(tellColor, 1f));
        }

        var textColor = isActive ? Vector4.One : whisper.Unread > 0 ? tellColor : Theme.Muted;
        var textPosition = min + new Vector2(padding, (height - ImGui.GetTextLineHeight()) / 2);
        draw.AddText(textPosition, Color(textColor, 1f), whisper.Label);

        // Derselbe Platz: ungelesen ein Punkt, beim Zeigen oder im offenen Tab das Kreuz.
        var center = new Vector2(max.X - padding / 2 - closeWidth / 2, min.Y + height / 2);
        if (whisper.Unread > 0 && !hovered)
        {
            draw.AddCircleFilled(center, 3 * scale, Color(tellColor, 1f));
        }
        else if (hovered || isActive)
        {
            var arm = 3 * scale;
            var cross = Color(overClose ? Theme.Gold : Theme.Muted, 1f);
            draw.AddLine(center - new Vector2(arm, arm), center + new Vector2(arm, arm), cross, 1.5f * scale);
            draw.AddLine(center + new Vector2(-arm, arm), center + new Vector2(arm, -arm), cross, 1.5f * scale);
        }

        if (hovered)
        {
            using var tooltip = ImRaii.Tooltip();
            ImGui.TextUnformatted(overClose ? L.CloseConversation : whisper.FullName);
            if (!overClose && whisper.Unread > 0)
                ImGui.TextUnformatted(L.Unread(whisper.Unread));
        }
    }

    /// <summary>Quadratischer Knopf mit mittig gezeichnetem Symbol.</summary>
    public static bool DrawIconButton(string id, FontAwesomeIcon symbol, float side, bool isOn, string? tooltip)
    {
        var clicked = ImGui.InvisibleButton(id, new Vector2(side, side));
        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var draw = ImGui.GetWindowDrawList();

        if (hovered || isOn)
            draw.AddRectFilled(min, ImGui.GetItemRectMax(), Color(Theme.Accent, 0.20f), 4 * ImGuiHelpers.GlobalScale);

        if (hovered && tooltip is not null)
        {
            using var hint = ImRaii.Tooltip();
            ImGui.TextUnformatted(tooltip);
        }

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = symbol.ToIconString();
            var position = min + (new Vector2(side, side) - ImGui.CalcTextSize(icon)) / 2;
            draw.AddText(position, Color(hovered || isOn ? Theme.Gold : Theme.Muted, 1f), icon);
        }

        return clicked;
    }

    private static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });
}
