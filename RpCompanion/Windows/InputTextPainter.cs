using System.Numerics;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Zeichnet den Text eines Eingabefelds selbst, in mehreren Farben. Das Feld bekommt
/// eine durchsichtige Textfarbe und liefert nur Auswahl und Tastatur. Jedes Zeichen
/// wird so genau einmal gezeichnet und sieht aus wie im Chatverlauf; darübergelegte
/// Farben würden es fett und unscharf machen.
/// </summary>
public static class InputTextPainter
{
    /// <param name="line">Eine Zeile des Textes, ohne Zeilenwechsel.</param>
    /// <param name="lineStart">Ihre Position im ganzen Text, auf den sich die Abschnitte beziehen.</param>
    public static void DrawLine(
        Vector2 position,
        string line,
        int lineStart,
        IReadOnlyList<TextSegment> segments,
        uint normal,
        uint highlighted,
        Vector2 clipMin,
        Vector2 clipMax)
    {
        var draw = ImGui.GetWindowDrawList();
        var segmentStart = 0;

        // Der Rand des Spiel-Looks einmal für die ganze Zeile, darüber die farbigen Abschnitte.
        if (Theme.GameLook)
        {
            draw.PushClipRect(clipMin, clipMax, true);
            Theme.AddEdge(draw, position, normal, line);
            draw.PopClipRect();
        }

        foreach (var segment in segments)
        {
            var from = Math.Max(segmentStart, lineStart) - lineStart;
            var to = Math.Min(segmentStart + segment.Text.Length, lineStart + line.Length) - lineStart;
            segmentStart += segment.Text.Length;

            if (from >= to)
                continue;

            // Immer die ganze Zeile zeichnen und nur den Abschnitt sichtbar lassen:
            // So stehen die Zeichen genau dort, wo das Feld sie erwartet.
            var left = from == 0 ? clipMin.X : position.X + ImGui.CalcTextSize(line[..from]).X;
            var right = to == line.Length ? clipMax.X : position.X + ImGui.CalcTextSize(line[..to]).X;

            draw.PushClipRect(
                new Vector2(Math.Max(left, clipMin.X), clipMin.Y),
                new Vector2(Math.Min(right, clipMax.X), clipMax.Y),
                true);
            var color = !segment.IsHighlighted ? normal
                : segment.Mark == RpMark.None ? highlighted
                : ImGui.GetColorU32(ChatColors.OfMark(segment.Mark, ImGui.ColorConvertU32ToFloat4(highlighted)));
            var start = draw.VtxBuffer.Size;
            draw.AddText(position, color, line);
            PhraseBrackets.Tint(draw, start, line);
            draw.PopClipRect();
        }
    }

    /// <summary>Der blinkende Cursor, den das Feld mit durchsichtigem Text nicht mehr zeigt.</summary>
    /// <param name="movedAt">Zeitpunkt der letzten Bewegung; kurz danach bleibt er sichtbar.</param>
    public static void DrawCaret(Vector2 position, string line, int column, uint color, double movedAt)
    {
        if ((ImGui.GetTime() - movedAt) % 1.2 > 0.8)
            return;

        var x = position.X + ImGui.CalcTextSize(line[..Math.Clamp(column, 0, line.Length)]).X;
        ImGui.GetWindowDrawList().AddLine(
            new Vector2(x, position.Y + 1), new Vector2(x, position.Y + ImGui.GetTextLineHeight() - 1), color);
    }
}
