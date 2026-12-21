using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Die Bauteile des Spiel-Looks, nachgezeichnet nach dem Chatfenster des Spiels: die
/// metallisch graue Tab-Leiste, runde Knöpfe mit hellem Ring, das dunkle Eingabefeld mit
/// heller Oberkante, cremeweiße Schrift mit goldenem Schein und die schmale Bildlaufleiste.
/// </summary>
public static class GameChrome
{
    // Cremeweiß mit goldenem Schein: Kanalname, Punkt am offenen Tab, Griff der Bildlaufleiste.
    public static readonly Vector4 GlowCore = new(1.00f, 0.99f, 0.91f, 1f);
    public static readonly Vector4 Glow = new(0.92f, 0.78f, 0.45f, 1f);

    // Die Tab-Leiste ist von oben nach unten heller, dann ab der Mitte dunkler, wie Metall.
    private const float BarAlpha = 0.66f;
    private static readonly (float At, float Grey)[] BarShades = [(0f, 0.47f), (0.46f, 0.36f), (0.52f, 0.24f), (1f, 0.25f)];
    private static readonly Vector4 Outline = new(0f, 0f, 0f, 0.45f);
    private static readonly Vector4 Highlight = new(1f, 1f, 1f, 0.34f);

    // Das Eingabefeld: fast schwarz, oben eine feine helle Kante, die rechte obere Ecke schräg.
    private static readonly Vector4 FieldColor = new(0f, 0f, 0f, 0.62f);
    private static readonly Vector4 FieldEdge = new(1f, 1f, 1f, 0.50f);

    /// <summary>Breite der Spalte links vom Verlauf, in der die Bildlaufleiste steht.</summary>
    public static float Gutter => ImGui.GetFrameHeight();

    /// <summary>Text in Cremeweiß mit goldenem Schein, wie der Kanalname über der Eingabe.</summary>
    public static void AddGlowText(ImDrawListPtr draw, Vector2 position, string text, float alpha = 1f)
    {
        if (text.Length == 0)
            return;

        var step = Step;
        var wide = Color(Glow, 0.14f * alpha);
        foreach (var direction in Sides)
            draw.AddText(position + direction * 2 * step, wide, text);

        var near = Color(Glow, 0.40f * alpha);
        foreach (var direction in Sides)
            draw.AddText(position + direction * step, near, text);

        var corner = Color(Glow, 0.24f * alpha);
        foreach (var direction in Corners)
            draw.AddText(position + direction * step, corner, text);

        draw.AddText(position, Color(GlowCore, alpha), text);
    }

    /// <summary>Ein kleiner leuchtender Punkt, wie vor dem Namen des offenen Tabs.</summary>
    public static void AddGlowDot(ImDrawListPtr draw, Vector2 center, float radius)
    {
        var scale = ImGuiHelpers.GlobalScale;
        draw.AddCircleFilled(center, radius + 1.6f * scale, Color(Glow, 0.30f));
        draw.AddCircleFilled(center, radius + 0.8f * scale, Color(Glow, 0.65f));
        draw.AddCircleFilled(center, radius, Color(GlowCore, 1f));
    }

    /// <summary>Die Leiste hinter den Tabs: an beiden Enden rund, oben hell, unten dunkler.</summary>
    public static void DrawBar(ImDrawListPtr draw, Vector2 min, Vector2 max)
    {
        var scale = ImGuiHelpers.GlobalScale;
        min = Floor(min);
        max = Floor(max);
        var height = max.Y - min.Y;
        var rounding = height / 2;

        // In Streifen, je Streifen ein anderes Grau. Auf ganze Pixel, sonst blitzen Fugen.
        var strips = Math.Max(1, (int)(height / (2 * scale)));
        for (var i = 0; i < strips; i++)
        {
            var top = MathF.Round(min.Y + height * i / strips);
            var bottom = MathF.Round(min.Y + height * (i + 1) / strips);
            var grey = Shade((i + 0.5f) / strips);
            draw.PushClipRect(new Vector2(min.X, top), new Vector2(max.X, bottom), true);
            draw.AddRectFilled(min, max, Color(new Vector4(grey, grey, grey, 1f), BarAlpha), rounding);
            draw.PopClipRect();
        }

        var line = min.Y + scale + 0.5f;
        draw.AddLine(
            new Vector2(min.X + rounding * 0.6f, line), new Vector2(max.X - rounding * 0.6f, line), Color(Highlight, Highlight.W), scale);
        draw.AddRect(min, max, Color(Outline, Outline.W), rounding, ImDrawFlags.None, scale);
    }

    /// <summary>Die Fuge zwischen zwei Tabs: eine helle Linie mit dunkler Kante.</summary>
    public static void DrawGroove(ImDrawListPtr draw, float x, float top, float bottom)
    {
        var scale = ImGuiHelpers.GlobalScale;
        x = MathF.Floor(x) + 0.5f;
        top += 2 * scale;
        bottom -= 1.5f * scale;
        draw.AddLine(new Vector2(x - scale, top), new Vector2(x - scale, bottom), Color(Outline, 0.30f), scale);
        draw.AddLine(new Vector2(x, top), new Vector2(x, bottom), Color(Vector4.One, 0.30f), scale);
    }

    /// <summary>Ein runder Knopf mit dunkler Mitte und hellem Ring, wie Zahnrad und Kreuz im Spiel.</summary>
    public static void DrawRoundButton(ImDrawListPtr draw, Vector2 center, float radius, bool hovered, bool isOn)
    {
        var scale = ImGuiHelpers.GlobalScale;
        draw.AddCircleFilled(center, radius, Color(new Vector4(0.10f, 0.10f, 0.10f, 1f), hovered ? 0.70f : 0.58f));

        var ring = isOn ? Glow : new Vector4(0.78f, 0.78f, 0.78f, 1f);
        draw.AddCircle(center, radius - 1.6f * scale, Color(ring, hovered || isOn ? 0.85f : 0.50f), 0, 1.6f * scale);
        draw.AddCircle(center, radius - 0.5f * scale, Color(Outline, Outline.W), 0, scale);
    }

    /// <summary>
    /// Das Eingabefeld: dunkel, links leicht gerundet, die rechte obere Ecke abgeschrägt und
    /// oben eine helle Kante. Vor dem Feld selbst zeichnen, es bleibt dann durchsichtig.
    /// </summary>
    public static void DrawField(ImDrawListPtr draw, Vector2 min, Vector2 max, bool active)
    {
        var scale = ImGuiHelpers.GlobalScale;
        min = Floor(min);
        max = Floor(max);
        var bevel = MathF.Min(5 * scale, (max.Y - min.Y) / 2);
        var rounding = 3 * scale;

        // Eine Fläche ohne Fugen: links die runden Ecken, rechts oben die Schräge.
        draw.PathArcTo(new Vector2(min.X + rounding, max.Y - rounding), rounding, MathF.PI / 2, MathF.PI, 4);
        draw.PathArcTo(new Vector2(min.X + rounding, min.Y + rounding), rounding, MathF.PI, MathF.PI * 1.5f, 4);
        draw.PathLineTo(new Vector2(max.X - bevel, min.Y));
        draw.PathLineTo(new Vector2(max.X, min.Y + bevel));
        draw.PathLineTo(max);
        draw.PathFillConvex(Color(FieldColor, active ? 0.72f : FieldColor.W));

        // Die helle Kante läuft oben entlang und an der Ecke schräg hinunter.
        var edge = Color(FieldEdge, active ? 0.70f : FieldEdge.W);
        var y = min.Y + 0.5f;
        draw.PathLineTo(new Vector2(min.X + rounding / 2, y));
        draw.PathLineTo(new Vector2(max.X - bevel, y));
        draw.PathLineTo(new Vector2(max.X - 0.5f, min.Y + bevel));
        draw.PathStroke(edge, ImDrawFlags.None, scale);
    }

    /// <summary>Drei schräge Striche oben rechts: Dort wird das Fenster größer gezogen.</summary>
    public static void DrawGripStripes(ImDrawListPtr draw, Vector2 corner, float size, bool hovered)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var color = Color(hovered ? GlowCore : new Vector4(0.80f, 0.80f, 0.80f, 1f), hovered ? 0.85f : 0.45f);

        // Parallel zur Diagonale der Ecke, die Striche werden zur Ecke hin länger.
        for (var i = 1; i <= 3; i++)
        {
            var reach = size * i / 3;
            draw.AddLine(corner + new Vector2(-reach, 0), corner + new Vector2(0, reach), color, scale);
        }
    }

    /// <summary>
    /// Die schmale Bildlaufleiste links: eine feine Linie, darauf ein leuchtender Griff.
    /// Hält fest, wo der Griff beim Ziehen angefasst wurde.
    /// </summary>
    public sealed class Scrollbar
    {
        // Abstand der Maus vom oberen Ende des Griffs, solange gezogen wird.
        private float? grab;

        /// <summary>Zeichnet die Leiste mittig bei <paramref name="x"/>; ändert den Cursor nicht.</summary>
        /// <param name="scroll">Scrollstand und größter Scrollstand des Verlaufs.</param>
        /// <param name="view">Sichtbare Höhe des Verlaufs.</param>
        /// <returns>Der gewünschte Scrollstand, wenn gezogen, geklickt oder gerollt wurde.</returns>
        public float? Draw(string id, float x, float top, float bottom, float scroll, float scrollMax, float view)
        {
            var scale = ImGuiHelpers.GlobalScale;
            var width = Gutter;
            var track = bottom - top;
            if (track < 4 * scale)
                return null;

            var cursor = ImGui.GetCursorPos();
            ImGui.SetCursorScreenPos(new Vector2(x - width / 2, top));
            ImGui.InvisibleButton(id, new Vector2(width, track));
            var hovered = ImGui.IsItemHovered();
            var active = ImGui.IsItemActive();
            var activated = ImGui.IsItemActivated();
            ImGui.SetCursorPos(cursor);

            var draw = ImGui.GetWindowDrawList();
            var lineX = MathF.Floor(x) + 0.5f;
            draw.AddLine(new Vector2(lineX, top), new Vector2(lineX, bottom), Color(Vector4.One, hovered ? 0.32f : 0.20f), scale);

            if (!active)
                grab = null;

            // Nichts zu scrollen: nur die Linie.
            if (scrollMax <= 0.5f)
                return null;

            var (offset, thumb) = ScrollThumb.Place(track, view, scroll, scrollMax, 2 * ImGui.GetTextLineHeight());
            var thumbTop = top + offset;
            var mouse = ImGui.GetIO().MousePos.Y;
            float? wanted = null;

            // Am Griff gepackt, bleibt er unter der Maus; daneben geklickt, springt seine Mitte hin.
            if (activated)
                grab = mouse >= thumbTop && mouse <= thumbTop + thumb ? mouse - thumbTop : thumb / 2;

            if (active && grab is { } held)
            {
                wanted = ScrollThumb.ScrollFor(mouse - held - top, track, thumb, scrollMax);
                thumbTop = top + ScrollThumb.Place(track, view, wanted.Value, scrollMax, thumb).Top;
            }
            else if (hovered && ImGui.GetIO().MouseWheel != 0)
            {
                wanted = Math.Clamp(scroll - ImGui.GetIO().MouseWheel * 3 * ImGui.GetTextLineHeight(), 0, scrollMax);
            }

            var half = 1.5f * scale;
            var min = new Vector2(lineX - half, thumbTop);
            var max = new Vector2(lineX + half, thumbTop + thumb);
            var glow = hovered || active ? 0.60f : 0.40f;
            draw.AddRectFilled(min - new Vector2(1.5f * scale), max + new Vector2(1.5f * scale), Color(Glow, glow * 0.5f), 3 * scale);
            draw.AddRectFilled(min - new Vector2(0.75f * scale), max + new Vector2(0.75f * scale), Color(Glow, glow), 2.5f * scale);
            draw.AddRectFilled(min, max, Color(GlowCore, 1f), half);
            return wanted;
        }
    }

    /// <summary>
    /// Der Griff oben rechts, an dem das Fenster wie im Spiel größer und kleiner gezogen wird.
    /// Die linke untere Ecke bleibt dabei stehen.
    /// </summary>
    public sealed class CornerGrip
    {
        private Vector2 anchor;
        private Vector2 offset;

        /// <summary>Im Verlauf aufrufen, bevor er gezeichnet wird; ändert den Cursor nicht.</summary>
        /// <returns>Neue Lage und Größe des Fensters, solange gezogen wird.</returns>
        public (Vector2 Position, Vector2 Size)? Draw(Vector2 windowPosition, Vector2 windowSize, Vector2 minimum)
        {
            var scale = ImGuiHelpers.GlobalScale;
            var size = 12 * scale;
            var corner = new Vector2(windowPosition.X + windowSize.X - 6 * scale, windowPosition.Y + 6 * scale);

            var cursor = ImGui.GetCursorPos();
            ImGui.SetCursorScreenPos(new Vector2(corner.X - size, corner.Y));
            ImGui.InvisibleButton("##grip", new Vector2(size + 4 * scale));
            var hovered = ImGui.IsItemHovered();
            var active = ImGui.IsItemActive();
            if (ImGui.IsItemActivated())
            {
                anchor = new Vector2(windowPosition.X, windowPosition.Y + windowSize.Y);
                offset = new Vector2(windowPosition.X + windowSize.X, windowPosition.Y) - ImGui.GetIO().MousePos;
            }

            ImGui.SetCursorPos(cursor);

            if (hovered || active)
                ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNesw);

            DrawGripStripes(ImGui.GetWindowDrawList(), corner, size, hovered || active);
            if (!active)
                return null;

            return CornerResize.Apply(anchor, ImGui.GetIO().MousePos + offset, minimum);
        }
    }

    private static readonly Vector2[] Sides = [new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];
    private static readonly Vector2[] Corners = [new(-1, -1), new(1, -1), new(-1, 1), new(1, 1)];

    // Eine Bildschirmzeile, auch bei Skalierung unter 100 %.
    private static float Step => MathF.Max(1f, MathF.Round(ImGuiHelpers.GlobalScale));

    private static float Shade(float at)
    {
        for (var i = 1; i < BarShades.Length; i++)
        {
            var (to, grey) = BarShades[i];
            var (from, previous) = BarShades[i - 1];
            if (at <= to)
                return previous + (grey - previous) * (at - from) / (to - from);
        }

        return BarShades[^1].Grey;
    }

    private static Vector2 Floor(Vector2 value) => new(MathF.Floor(value.X), MathF.Floor(value.Y));

    private static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });
}
