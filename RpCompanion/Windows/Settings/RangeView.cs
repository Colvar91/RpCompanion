using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows.Settings;

/// <summary>
/// Zeigt die Chat-Reichweite als Bild: der eigene Charakter in der Mitte, um ihn herum andere
/// in verschiedenen Entfernungen. Wer im Kreis steht, ist zu hören.
/// </summary>
public static class RangeView
{
    private const float Height = 150;

    // Der Boden liegt schräg vor einem, deshalb ist der Kreis flacher als breit.
    private const float Tilt = 0.25f;

    // Entfernung in Yalm und Richtung.
    private static readonly (float Distance, float Angle)[] People =
        [(3.5f, 0.5f), (6, 3.6f), (8, 5.0f), (12, 2.6f), (15, 0.1f), (19, 4.1f), (24, 3.05f), (30, 6.1f), (37, 2.75f), (45, 0.35f)];

    /// <param name="yalms">Die Reichweite; null, wenn alles zu hören ist.</param>
    public static void Draw(SettingsUi ui, int? yalms)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var min = ui.Canvas(Height * scale);
        var size = new Vector2(ui.Width, Height * scale);
        var max = min + size;
        var draw = ImGui.GetWindowDrawList();
        var rounding = 9 * scale;

        SettingsUi.Gradient(
            draw, min, max, rounding, new Vector4(0.13f, 0.12f, 0.21f, 1f), new Vector4(0.08f, 0.09f, 0.12f, 1f));

        var center = min + new Vector2(size.X / 2, size.Y * 0.52f);
        var widest = MathF.Min(size.X / 2 - 14 * scale, (size.Y / 2 - 8 * scale) / Tilt);

        // Nah liegt vieles beieinander, deshalb wächst der Kreis dort schneller.
        float Radius(float distance) => widest * MathF.Pow(distance / ChatRange.Largest, 0.72f);

        var limited = ui.Motion.To(ImGui.GetID("viewLimited"), yalms is not null, 9f);
        var range = ui.Motion.To(ImGui.GetID("viewRange"), yalms ?? ChatRange.Largest, 10f);
        var radius = Radius(range);

        draw.PushClipRect(min, max, true);
        Ellipse(radius);
        draw.PathFillConvex(SettingsUi.Color(Theme.Accent, 0.05f + 0.11f * limited));
        Ellipse(radius);
        draw.PathStroke(SettingsUi.Color(Theme.Accent, 0.15f + 0.75f * limited), ImDrawFlags.Closed, 1.6f * scale);

        // Eine Welle läuft vom Charakter bis zum Rand, wie Worte, die man noch hört.
        if (!ui.Motion.Reduced)
        {
            for (var i = 0; i < 2; i++)
            {
                var wave = ((float)ImGui.GetTime() * 0.32f + i * 0.5f) % 1f;
                Ellipse(radius * Motion.EaseOut(wave));
                draw.PathStroke(SettingsUi.Color(Theme.Gold, 0.35f * (1f - wave)), ImDrawFlags.Closed, scale);
            }
        }

        for (var i = 0; i < People.Length; i++)
        {
            var (distance, angle) = People[i];
            var heard = ui.Motion.To(ImGui.GetID($"person{i}"), yalms is not { } limit || distance <= limit, 9f);
            var at = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * Tilt) * Radius(distance);
            Person(at, Vector4.Lerp(new Vector4(0.42f, 0.41f, 0.48f, 0.55f), ChatColors.Speech, heard), 1f);
            if (heard > 0.02f)
                Bubble(at + new Vector2(5, -19) * scale, heard, i);
        }

        Person(center, Theme.Accent, 1.25f);
        draw.PopClipRect();
        draw.AddRect(min, max, SettingsUi.Color(Theme.Gold, 0.14f), rounding, ImDrawFlags.None, scale);

        if (yalms is { } shown)
        {
            var text = L.RangeValue(shown);
            SettingsUi.Text(
                new Vector2(max.X - 10 * scale - ImGui.CalcTextSize(text).X, min.Y + 7 * scale), Theme.Gold, text);
        }

        void Ellipse(float r)
        {
            for (var i = 0; i < 64; i++)
            {
                var angle = MathF.Tau * i / 64;
                draw.PathLineTo(center + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * Tilt) * r);
            }
        }

        void Person(Vector2 feet, Vector4 color, float big)
        {
            var body = 4.2f * scale * big;
            draw.AddCircleFilled(feet, body * 1.1f, SettingsUi.Color(Vector4.Zero, 0.25f));
            draw.AddRectFilled(
                feet + new Vector2(-body * 0.85f, -body * 2f), feet + new Vector2(body * 0.85f, 0),
                SettingsUi.Color(color), body * 0.8f);
            draw.AddCircleFilled(feet - new Vector2(0, body * 2.7f), body * 0.75f, SettingsUi.Color(color));
        }

        void Bubble(Vector2 corner, float shown, int index)
        {
            var to = corner + new Vector2(17, 9) * scale * shown;
            draw.AddRectFilled(corner, to, SettingsUi.Color(Vector4.One, 0.88f * shown), 4 * scale);
            for (var dot = 0; dot < 3; dot++)
            {
                var hop = ui.Motion.Reduced ? 0 : MathF.Max(0, MathF.Sin((float)ImGui.GetTime() * 4f - dot * 0.7f - index));
                draw.AddCircleFilled(
                    corner + new Vector2(4.5f + dot * 4, 4.8f - 1.2f * hop) * scale, 1.2f * scale,
                    SettingsUi.Color(new Vector4(0.25f, 0.22f, 0.33f, 1f), shown));
            }
        }
    }
}
