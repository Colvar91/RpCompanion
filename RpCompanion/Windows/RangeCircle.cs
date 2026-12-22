using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Zeigt die Chat-Reichweite als Kreis auf dem Boden um den eigenen Charakter: dauerhaft,
/// wenn gewünscht, sonst kurz, während man sie einstellt.
/// </summary>
public sealed class RangeCircle(IObjectTable objects, IGameGui gameGui, Configuration configuration, Func<bool> canDraw)
{
    private const int Segments = 96;

    // So lange bleibt der Kreis nach dem Einstellen stehen, die letzten Millisekunden verblassend.
    private const long PreviewMs = 2500;
    private const long FadeMs = 700;

    private readonly Vector2[] points = new Vector2[Segments];
    private readonly bool[] inFront = new bool[Segments];
    private long previewUntil;

    /// <summary>Den Kreis kurz zeigen, etwa solange der Regler bewegt wird.</summary>
    public void Preview() => previewUntil = Environment.TickCount64 + PreviewMs;

    /// <summary>Im Zeichnen-Ereignis aufrufen, hinter allen Fenstern.</summary>
    public void Draw()
    {
        var alpha = Opacity();
        if (alpha <= 0 || !canDraw() || objects.LocalPlayer is not { } me)
            return;

        var radius = (float)ChatRange.Clamp(configuration.ChatRangeYalms);
        var origin = ImGui.GetMainViewport().Pos;
        var allInFront = true;
        var label = -1;

        for (var i = 0; i < Segments; i++)
        {
            var angle = MathF.Tau * i / Segments;
            var world = me.Position + new Vector3(MathF.Cos(angle) * radius, 0, MathF.Sin(angle) * radius);

            // Liegt ein Punkt hinter der Kamera, stimmt seine Lage auf dem Bildschirm nicht.
            inFront[i] = gameGui.WorldToScreen(world, out var screen, out _);
            points[i] = origin + screen;
            allInFront &= inFront[i];

            // Die Beschriftung kommt an den Rand, der der Kamera am nächsten ist.
            if (inFront[i] && (label < 0 || points[i].Y > points[label].Y))
                label = i;
        }

        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetBackgroundDrawList();

        // Steht die Kamera im Kreis, wäre die Fläche verzerrt; dann bleibt es beim Rand.
        if (allInFront)
        {
            foreach (var point in points)
                draw.PathLineTo(point);

            draw.PathFillConvex(ImGui.GetColorU32(Theme.Accent with { W = 0.10f * alpha }));
        }

        var shadow = ImGui.GetColorU32(new Vector4(0, 0, 0, 0.45f * alpha));
        var line = ImGui.GetColorU32(Theme.Gold with { W = 0.90f * alpha });
        for (var i = 0; i < Segments; i++)
        {
            var next = (i + 1) % Segments;
            if (!inFront[i] || !inFront[next])
                continue;

            draw.AddLine(points[i], points[next], shadow, 4.5f * scale);
            draw.AddLine(points[i], points[next], line, 2f * scale);
        }

        if (label < 0)
            return;

        var text = L.RangeValue((int)radius);
        var position = points[label] - new Vector2(ImGui.CalcTextSize(text).X / 2, -4 * scale);
        draw.AddText(position + new Vector2(scale, scale), shadow, text);
        draw.AddText(position, line, text);
    }

    private float Opacity()
    {
        if (configuration.LimitChatRange && configuration.ShowRangeCircle)
            return 1;

        var left = previewUntil - Environment.TickCount64;
        return left <= 0 ? 0 : Math.Min(1, left / (float)FadeMs);
    }
}
