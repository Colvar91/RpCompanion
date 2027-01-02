using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Die Wellenlinien unter falsch geschriebenen Wörtern. Jedes Textfeld braucht sein eigenes Exemplar.</summary>
public sealed class SpellMarks(InputCompletion completion)
{
    // Solange jemand an einem Wort schreibt, ist es noch nicht falsch.
    private const double Patience = 1.0;

    private (string Text, SpellChecker Checker, int Version, IReadOnlyList<UnknownWord> Words)? cached;

    /// <summary>Die falschen Wörter des Textes; leer, wenn die Rechtschreibhilfe aus ist.</summary>
    /// <param name="caret">Wo der Cursor steht, null ohne Cursor.</param>
    /// <param name="movedAt">Wann er sich zuletzt bewegt hat.</param>
    public IReadOnlyList<UnknownWord> Find(string text, int? caret, double movedAt)
    {
        if (completion.Spelling is not { } checker)
        {
            cached = null;
            return [];
        }

        if (cached is not { } known || known.Text != text || known.Checker != checker || known.Version != checker.Version)
            cached = known = (text, checker, checker.Version, checker.Check(text));

        if (caret is not { } at || ImGui.GetTime() - movedAt > Patience)
            return known.Words;

        return [.. known.Words.Where(word => at <= word.Start || at > word.End)];
    }

    /// <summary>Unterstreicht, was in dieser Zeile steht; ein Rechtsklick öffnet die Vorschläge.</summary>
    /// <param name="lineStart">Die Position der Zeile im ganzen Text, auf den sich die Wörter beziehen.</param>
    public void DrawLine(
        Vector2 position, string line, int lineStart, IReadOnlyList<UnknownWord> words, bool active, Vector2 clipMin, Vector2 clipMax)
    {
        if (words.Count == 0)
            return;

        var height = ImGui.GetTextLineHeight();
        var draw = ImGui.GetWindowDrawList();
        draw.PushClipRect(clipMin, clipMax, true);

        // In einer langen Zeile stehen links vom Feld womöglich Tausende Wörter. Jedes vom Anfang an
        // zu messen, würde das Spiel ruckeln lassen: Gemessen wird nur ab dem ersten, das zu sehen ist.
        var first = FirstVisible(position.X, line, lineStart, words, clipMin.X);
        var start = first < words.Count ? Math.Min(words[first].Start - lineStart, line.Length) : 0;
        var x = position.X + ImGui.CalcTextSize(line[..start]).X;
        for (var i = first; i < words.Count; i++)
        {
            var word = words[i];
            var from = word.Start - lineStart;
            if (from + word.Length > line.Length)
                break;

            var left = x + ImGui.CalcTextSize(line[start..from]).X;
            if (left > clipMax.X)
                break;

            var right = x + ImGui.CalcTextSize(line[start..(from + word.Length)]).X;

            DrawWave(draw, left, right, position.Y + height - 1.5f * ImGuiHelpers.GlobalScale);
            if (!active || !ImGui.IsMouseHoveringRect(new Vector2(left, position.Y), new Vector2(right, position.Y + height))
                || !ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            {
                continue;
            }

            if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                completion.RequestAt(word);
            else if (!completion.IsOpen)
                Theme.Tooltip(L.SpellingTooltip);
        }

        draw.PopClipRect();
    }

    /// <summary>Das erste Wort dieser Zeile, das nicht ganz links vom Rand steht.</summary>
    private static int FirstVisible(float x, string line, int lineStart, IReadOnlyList<UnknownWord> words, float edge)
    {
        var (low, high) = (0, words.Count);
        while (low < high)
        {
            var middle = (low + high) / 2;
            var start = words[middle].Start - lineStart;
            var end = words[middle].End - lineStart;
            if (start < 0 || (end <= line.Length && x + ImGui.CalcTextSize(line[..end]).X < edge))
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }

    private static void DrawWave(ImDrawListPtr draw, float left, float right, float middle)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var step = 2f * scale;
        var up = true;
        for (var x = left; x < right; x += step)
        {
            draw.PathLineTo(new Vector2(x, middle + (up ? -scale : scale)));
            up = !up;
        }

        draw.PathLineTo(new Vector2(right, middle));
        draw.PathStroke(ImGui.GetColorU32(ChatColors.Error), ImDrawFlags.None, 1.2f * scale);
    }
}
