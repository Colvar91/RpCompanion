using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Lässt Fenster des Spiels über unseren Fenstern liegen. ImGui zeichnet immer über das
/// Spiel; deshalb werden dort, wo ein Spielfenster liegt, unsere Zeichenbefehle
/// abgeschnitten, und Mausklicks gehen dort ans Spiel.
/// </summary>
public sealed unsafe class WindowOcclusion(IGameWindows game)
{
    // Zeichnet unser Fenster etwas über seinen Rand hinaus, bleibt also unbeschnitten.
    private const float Margin = 64;


    /// <summary>Die Maus steht auf einem Spielfenster, das über unseren Fenstern liegt.</summary>
    public bool PointerOverGameWindow
    {
        get
        {
            if (game.Covering.Count == 0)
                return false;

            // Wer gerade etwas zieht oder anklickt, behält es in der Hand.
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsMouseDown(ImGuiMouseButton.Right))
                return false;

            var mouse = ImGui.GetMousePos() - ImGui.GetMainViewport().Pos;
            return game.Covering.Any(area => area.Contains(mouse.X, mouse.Y));
        }
    }

    /// <summary>Nach dem Zeichnen der Fenster, vor ImGui.Render aufrufen.</summary>
    /// <param name="names">
    /// Namen der Fenster. Mit ausgeschnitten wird alles, was darin liegt oder daraus aufgeht:
    /// Unterbereiche, Menüs und Tooltips.
    /// </param>
    public void Apply(params string[] names)
    {
        if (game.Covering.Count == 0)
            return;

        var main = ImGui.GetMainViewport();
        var offset = main.Pos;
        var covering = game.Covering
            .Select(area => new Area(area.Left + offset.X, area.Top + offset.Y, area.Right + offset.X, area.Bottom + offset.Y))
            .ToList();

        var windows = ImGui.GetCurrentContext().Windows;
        for (var i = 0; i < windows.Size; i++)
        {
            var window = windows[i];

            // Außerhalb des Spielfensters (eigener Monitor) liegt kein Spielfenster davor.
            if (!window.Active || window.Hidden || window.DrawList.IsNull || window.ViewportId != main.ID)
                continue;

            // Jedes Fenster mit seiner eigenen Fläche: Tooltips ragen oft über den Chat hinaus.
            var rect = new Area(
                window.Pos.X - Margin, window.Pos.Y - Margin,
                window.Pos.X + window.Size.X + Margin, window.Pos.Y + window.Size.Y + Margin);

            // Meist liegt nichts davor: dann bleibt alles, wie es ist.
            if (!covering.Any(area => area.Overlaps(rect)) || OwnerOf(window) is not { } owner || !names.Contains(owner))
                continue;

            Cut(window.DrawList, FreeSpace.Of(rect, covering));
        }
    }

    /// <summary>
    /// Zu welchem Hauptfenster es gehört. Unterbereiche und Menüs führen über ihren Ursprung
    /// dorthin, Tooltips über das Fenster, in dem sie aufgerufen wurden.
    /// </summary>
    private static string? OwnerOf(ImGuiWindowPtr window)
    {
        var root = window.RootWindowPopupTree;
        if ((window.Flags & ImGuiWindowFlags.Tooltip) != 0 && !window.ParentWindowInBeginStack.IsNull)
            root = window.ParentWindowInBeginStack.RootWindowPopupTree;

        return root.IsNull ? null : Marshal.PtrToStringUTF8((nint)root.Name);
    }

    /// <summary>
    /// Der erste Bereich ersetzt die Beschneidung der vorhandenen Befehle, für jeden
    /// weiteren kommen Kopien hinzu. Innerhalb eines Bereichs bleibt die Reihenfolge, so
    /// wie sie war; die Bereiche überschneiden sich nicht.
    /// </summary>
    private static void Cut(ImDrawListPtr draw, IReadOnlyList<Area> free)
    {
        var count = draw.CmdBuffer.Size;
        var originals = new ImDrawCmd[count];
        for (var i = 0; i < count; i++)
            originals[i] = draw.CmdBuffer.Data[i];

        for (var part = 0; part < free.Count || part == 0; part++)
        {
            for (var i = 0; i < count; i++)
            {
                var source = originals[i];

                // Leere Befehle und Rückrufe des Zeichners bleiben unberührt.
                if (source.ElemCount == 0 || source.UserCallback != null)
                    continue;

                var clip = part < free.Count ? Clip(source.ClipRect, free[part]) : default;
                var empty = part >= free.Count || clip.Z <= clip.X || clip.W <= clip.Y;

                if (part == 0)
                {
                    if (empty)
                        draw.CmdBuffer.Data[i].ElemCount = 0;
                    else
                        draw.CmdBuffer.Data[i].ClipRect = clip;

                    continue;
                }

                if (empty)
                    continue;

                draw.AddDrawCmd();
                var added = draw.CmdBuffer.Data + (draw.CmdBuffer.Size - 1);
                *added = source;
                added->ClipRect = clip;
            }
        }
    }

    private static Vector4 Clip(Vector4 rect, Area area) => new(
        Math.Max(rect.X, area.Left), Math.Max(rect.Y, area.Top),
        Math.Min(rect.Z, area.Right), Math.Min(rect.W, area.Bottom));
}
