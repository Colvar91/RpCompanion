using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Die Auswahl der Schrift: Jeder Name steht in seiner eigenen.</summary>
public static class FontPicker
{
    // Erst die breiten, dann die schmale, dann die besonderen.
    private static readonly ChatFont[] Order =
    [
        ChatFont.NotoSans,
        ChatFont.AtkinsonHyperlegible,
        ChatFont.OpenSans,
        ChatFont.FiraSans,
        ChatFont.RobotoCondensed,
        ChatFont.Gelasio,
        ChatFont.OpenDyslexic,
        ChatFont.Dalamud,
    ];

    /// <summary>Alle Namen, für die Suche.</summary>
    public static string Names => string.Join(' ', Order.Select(L.FontName));

    /// <returns>Die angeklickte Schrift, sonst null.</returns>
    public static ChatFont? Draw(SettingsUi ui, SettingsFonts fonts, ChatFont current)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var gap = 8 * scale;
        var height = 38 * scale;
        var columns = ui.Width >= 580 * scale ? 3 : 2;
        var rows = (Order.Length + columns - 1) / columns;
        var min = ui.Canvas(rows * height + (rows - 1) * gap);
        var after = ImGui.GetCursorScreenPos();
        var size = new Vector2((ui.Width - gap * (columns - 1)) / columns, height);
        ChatFont? clicked = null;

        for (var i = 0; i < Order.Length; i++)
        {
            var font = Order[i];
            using var id = ImRaii.PushId(i);
            var from = min + new Vector2(i % columns * (size.X + gap), i / columns * (height + gap));
            ImGui.SetCursorScreenPos(from);
            if (ImGui.InvisibleButton("##font", size))
                clicked = font;

            var hover = ui.Motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered());
            var on = ui.Motion.To(ImGui.GetID("on"), font == current, 14f);
            if (ImGui.IsItemHovered())
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                Theme.Tooltip(L.FontHint(font));
            }

            var draw = ImGui.GetWindowDrawList();
            var rounding = 8 * scale;
            SettingsUi.Glow(draw, from, from + size, rounding, Theme.Accent, 0.22f * on);
            draw.AddRectFilled(
                from, from + size,
                SettingsUi.Color(Vector4.Lerp(new Vector4(0.11f, 0.10f, 0.155f, 1f), new Vector4(0.33f, 0.20f, 0.17f, 1f), on)),
                rounding);
            draw.AddRect(
                from, from + size,
                SettingsUi.Color(Vector4.Lerp(Theme.Gold with { W = 0.14f + 0.25f * hover }, Theme.Accent, on)),
                rounding, ImDrawFlags.None, (1 + 0.5f * on) * scale);

            using (fonts.PushSample(font))
            {
                SettingsUi.Text(
                    from + new Vector2(12 * scale + 3 * scale * hover, (height - ImGui.GetTextLineHeight()) / 2),
                    Vector4.One with { W = 0.78f + 0.22f * MathF.Max(on, hover) }, L.FontName(font));
            }

            if (on > 0.01f)
            {
                var center = from + new Vector2(size.X - 16 * scale, height / 2);
                draw.AddCircleFilled(center, 8 * scale * on, SettingsUi.Color(Theme.Accent));
                SettingsUi.Icon(center, FontAwesomeIcon.Check, Vector4.One with { W = on }, 0.62f);
            }
        }

        ImGui.SetCursorScreenPos(after);
        return clicked;
    }
}
