using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Basis der Fenster neben dem Chat. Der Chat des Spiels hat keinen Rahmen, seine Fenster schon:
/// Im Spiel-Look bekommen sie deshalb Rahmen, Titelzeile, runde Knöpfe und Größengriff wie dort.
/// </summary>
public abstract class FramedWindow(string name, WindowTitleFont titleFont) : ThemedWindow(name)
{
    // In Pixeln bei Skalierung 1.
    private const float TitleBar = 35;
    private const float ButtonSide = 21;
    private const float ButtonGap = 5;

    // Fenster sind im Spiel fast deckend, egal wie durchsichtig der Chat ist.
    private const float GameOpacity = 0.93f;

    protected static readonly Vector4 GameTitle = new(0.94f, 0.93f, 0.89f, 1f);
    protected static readonly Vector4 GameSubtitle = new(0.70f, 0.70f, 0.70f, 1f);

    private bool framed;

    /// <summary>Höhe der Titelzeile.</summary>
    protected static float GameHeaderHeight => TitleBar * ImGuiHelpers.GlobalScale;

    /// <summary>Wo der Titel links beginnt.</summary>
    protected static float GameTitleStart =>
        ImGui.GetWindowPos().X + ImGui.GetStyle().WindowPadding.X + 2 * ImGuiHelpers.GlobalScale;

    public override void PreDraw()
    {
        base.PreDraw();

        // Merken: Wechselt der Look mitten im Bild, muss PostDraw trotzdem dasselbe zurücknehmen.
        framed = Theme.GameLook;
        if (!framed)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(11, 11) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6, 6) * scale);

        // Die Striche in der Ecke zeichnet DrawGameFrame.
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Vector4.Zero);
    }

    public override void PostDraw()
    {
        if (framed)
        {
            ImGui.PopStyleColor(3);
            ImGui.PopStyleVar(2);
        }

        base.PostDraw();
    }

    /// <summary>Hintergrund, Rahmen und die Striche in der Ecke; vor allem anderen im Fenster zeichnen.</summary>
    protected static void DrawGameFrame(bool focused)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        var draw = ImGui.GetWindowDrawList();
        GameChrome.DrawWindow(draw, min, max, GameHeaderHeight, GameOpacity, focused);

        var corner = max - new Vector2(4 * scale);
        var grip = 9 * scale;
        var overGrip = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem)
            && ImGui.IsMouseHoveringRect(corner - new Vector2(grip), max, false);
        draw.PushClipRect(min, max, false);
        GameChrome.DrawResizeStripes(draw, corner, grip, overGrip);
        draw.PopClipRect();
    }

    /// <summary>Platz für runde Knöpfe rechts in der Titelzeile, der erste ganz links.</summary>
    protected static (Vector2 Position, float Side, Vector2 Spacing) GameButtons(int count)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = ButtonSide * scale;
        var gap = ButtonGap * scale;
        var left = ImGui.GetWindowSize().X - 9 * scale - count * side - (count - 1) * gap;
        return (new Vector2(left, (GameHeaderHeight - side) / 2), side, new Vector2(gap, 0));
    }

    /// <summary>Groß in der Schrift der Fenstertitel.</summary>
    /// <param name="glow">Wie stark er golden leuchtet, 0 bis 1.</param>
    /// <returns>Wo er rechts endet und auf welcher Höhe seine Grundlinie liegt.</returns>
    protected (float Right, float Baseline) DrawGameTitle(float x, string text, Vector4 color, float glow = 0)
    {
        var draw = ImGui.GetWindowDrawList();
        using var font = titleFont.Push(text);
        var size = ImGui.CalcTextSize(text);
        var position = new Vector2(x, ImGui.GetWindowPos().Y + MathF.Round((GameHeaderHeight - size.Y) / 2));
        Theme.AddText(draw, position, ImGui.GetColorU32(color), text);
        if (glow > 0)
            GameChrome.AddGlowText(draw, position, text, glow);

        return (x + size.X, position.Y + Ascent());
    }

    /// <summary>Klein neben dem Titel, auf derselben Grundlinie.</summary>
    protected static void DrawGameSubtitle(float x, float baseline, string text, Vector4 color) => Theme.AddText(
        ImGui.GetWindowDrawList(), new Vector2(x, MathF.Round(baseline - Ascent())), ImGui.GetColorU32(color), text);

    /// <summary>Unter der Titelzeile geht es mit dem Inhalt weiter.</summary>
    protected static void EndGameHeader() => ImGui.SetCursorPos(
        new Vector2(ImGui.GetStyle().WindowPadding.X, GameHeaderHeight + 6 * ImGuiHelpers.GlobalScale));

    /// <summary>So weit steht die Grundlinie der jetzigen Schrift unter ihrer Oberkante.</summary>
    private static float Ascent() => ImGui.GetFont().Ascent * ImGui.GetFontSize() / ImGui.GetFont().FontSize;
}
