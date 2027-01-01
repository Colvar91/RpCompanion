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
        foreach (var word in words)
        {
            var from = word.Start - lineStart;
            if (from < 0 || from + word.Length > line.Length)
                continue;

            var left = position.X + ImGui.CalcTextSize(line[..from]).X;
            var right = position.X + ImGui.CalcTextSize(line[..(from + word.Length)]).X;
            if (right < clipMin.X || left > clipMax.X)
                continue;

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
