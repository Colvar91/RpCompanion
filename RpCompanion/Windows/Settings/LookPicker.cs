using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;

namespace RpCompanion.Windows.Settings;

/// <summary>Die Auswahl des Stils: drei Kacheln, in denen ein kleiner Chat in diesem Stil läuft.</summary>
public static class LookPicker
{
    private const float MockHeight = 88;

    private static readonly Vector4 Grey = new(0.78f, 0.77f, 0.74f, 1f);

    // Wie breit die Zeilen des kleinen Chats sind und welche Farbe sie haben.
    private static readonly (float Width, Func<Vector4> Color)[] Lines =
    [
        (0.82f, () => ChatColors.Emote),
        (0.60f, () => ChatColors.Speech),
        (0.74f, () => ChatColors.Get(Models.ChatColor.Party)),
        (0.48f, () => ChatColors.Get(Models.ChatColor.Tell)),
        (0.66f, () => ChatColors.Emote),
    ];

    /// <returns>Der angeklickte Stil, sonst null.</returns>
    public static Look? Draw(SettingsUi ui, Look current)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var looks = Enum.GetValues<Look>();
        var line = ImGui.GetTextLineHeight();
        var gap = 10 * scale;
        var width = (ui.Width - gap * (looks.Length - 1)) / looks.Length;
        var padding = 9 * scale;
        var textHeight = looks.Max(look => ImGui.CalcTextSize(L.LookHint(look), false, width - 2 * padding).Y);
        var height = MockHeight * scale + padding + line + 3 * scale + textHeight + padding;
        var min = ui.Canvas(height);
        var after = ImGui.GetCursorScreenPos();
        Look? clicked = null;

        for (var i = 0; i < looks.Length; i++)
        {
            using var id = ImRaii.PushId(i);
            var tile = min + new Vector2(i * (width + gap), 0);
            var size = new Vector2(width, height);
            ImGui.SetCursorScreenPos(tile);
            if (ImGui.InvisibleButton("##look", size))
                clicked = looks[i];

            var hovered = ImGui.IsItemHovered();
            if (hovered)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

            DrawTile(
                ui, looks[i], tile, size, textHeight,
                ui.Motion.To(ImGui.GetID("on"), looks[i] == current, 12f), ui.Motion.To(ImGui.GetID("hover"), hovered));
        }

        ImGui.SetCursorScreenPos(after);
        return clicked;
    }

    private static void DrawTile(
        SettingsUi ui, Look look, Vector2 min, Vector2 size, float textHeight, float on, float hover)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var rounding = 9 * scale;

        // Unter der Maus hebt sich die Kachel ein wenig.
        min.Y -= 2 * scale * hover;
        var max = min + size;
        SettingsUi.Glow(draw, min, max, rounding, Theme.Accent, 0.30f * on + 0.12f * hover);
        draw.AddRectFilled(min, max, SettingsUi.Color(new Vector4(0.10f, 0.09f, 0.14f, 1f)), rounding);

        var mock = new Vector2(max.X, min.Y + MockHeight * scale);
        var time = ui.Motion.Reduced ? 0 : (float)ImGui.GetTime();
        ChatPreview.DrawDusk(draw, min, mock, rounding, time, ImDrawFlags.RoundCornersTop);

        // Geschrieben wird nur in der gewählten Kachel und unter der Maus, sonst wäre es unruhig.
        var margin = new Vector2(10, 9) * scale;
        DrawMock(draw, look, min + margin, mock - margin, !ui.Motion.Reduced && on + hover > 0.5f ? time : null);

        draw.AddRectFilled(
            mock - new Vector2(size.X, 0), mock + new Vector2(0, scale), SettingsUi.Color(Theme.Gold, 0.25f));
        draw.AddRect(
            min, max, SettingsUi.Color(Vector4.Lerp(Theme.Gold with { W = 0.16f + 0.2f * hover }, Theme.Accent, on)),
            rounding, ImDrawFlags.None, (1 + on) * scale);

        var text = new Vector2(min.X + 9 * scale, mock.Y + 9 * scale);
        SettingsUi.Text(text, Vector4.Lerp(Vector4.One with { W = 0.85f }, Theme.Gold, on), L.LookName(look));
        SettingsUi.Text(
            text + new Vector2(0, ImGui.GetTextLineHeight() + 3 * scale), Theme.Muted, L.LookHint(look), size.X - 18 * scale);

        if (on <= 0.01f)
            return;

        var center = new Vector2(max.X - 15 * scale, mock.Y + 9 * scale + ImGui.GetTextLineHeight() / 2);
        draw.AddCircleFilled(center, 8 * scale * on, SettingsUi.Color(Theme.Accent));
        SettingsUi.Icon(center, FontAwesomeIcon.Check, Vector4.One with { W = on }, 0.62f);
    }

    /// <summary>Der kleine Chat: Fenster, Tabs, Zeilen und Eingabe.</summary>
    /// <param name="time">Lässt die Zeilen nacheinander schreiben; ohne Angabe stehen alle da.</param>
    private static void DrawMock(ImDrawListPtr draw, Look look, Vector2 min, Vector2 max, float? time)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var game = look == Look.Game;
        var rounding = look == Look.Standard ? 5 * scale : 0;
        var small = look == Look.Standard ? 2 * scale : 0;
        var tabHeight = 6 * scale;
        var padding = (look == Look.Standard ? 6 : 4) * scale;

        if (game)
        {
            // Zum Rand hin auslaufend wie im Spiel.
            for (var i = 0; i < 3; i++)
            {
                var inset = new Vector2(2 * scale * i);
                draw.AddRectFilled(min + inset, max - inset, SettingsUi.Color(Vector4.Zero, 0.26f), 3 * scale);
            }
        }
        else
        {
            draw.AddRectFilled(min, max, SettingsUi.Color(Theme.WindowBackground, 0.92f), rounding);
            draw.AddRect(min, max, SettingsUi.Color(Theme.Gold, 0.45f), rounding, ImDrawFlags.None, scale);
        }

        // Tabs oben, im Spiel unten.
        var tabY = game ? max.Y - padding - tabHeight : min.Y + padding;
        for (var i = 0; i < 3; i++)
        {
            var from = new Vector2(min.X + padding + i * 20 * scale, tabY);
            var color = game ? Grey with { W = i == 0 ? 0.55f : 0.22f } : i == 0 ? Theme.Accent : Vector4.One with { W = 0.13f };
            draw.AddRectFilled(from, from + new Vector2(17 * scale, tabHeight), SettingsUi.Color(color), small);
        }

        var top = game ? min.Y + padding : tabY + tabHeight + padding;
        var inputTop = (game ? tabY - padding : max.Y - padding) - 7 * scale;
        var step = (look == Look.Standard ? 9.5f : 7.5f) * scale;
        var thick = 3 * scale;
        var available = max.X - min.X - 2 * padding;

        // Alle sieben Sekunden fängt die Szene von vorn an.
        for (var i = 0; i < Lines.Length && top + i * step + thick < inputTop - 2 * scale; i++)
        {
            var written = time is { } now ? Motion.EaseOut((now % 7f - 0.45f * i) / 0.8f) : 1f;
            if (written <= 0)
                continue;

            var from = new Vector2(min.X + padding, top + i * step);
            draw.AddRectFilled(
                from, from + new Vector2(available * Lines[i].Width * written, thick),
                SettingsUi.Color(Lines[i].Color(), 0.9f), thick / 2);
        }

        draw.AddRectFilled(
            new Vector2(min.X + padding, inputTop), new Vector2(max.X - padding, inputTop + 7 * scale),
            SettingsUi.Color(game ? Vector4.Zero with { W = 0.55f } : Vector4.One with { W = 0.10f }), small);

        // Der Cursor in der Eingabe blinkt.
        if (time % 1f < 0.55f)
        {
            var cursor = new Vector2(min.X + padding + 3 * scale, inputTop + 1.5f * scale);
            draw.AddLine(cursor, cursor + new Vector2(0, 4 * scale), SettingsUi.Color(Vector4.One, 0.8f), scale);
        }
    }
}
