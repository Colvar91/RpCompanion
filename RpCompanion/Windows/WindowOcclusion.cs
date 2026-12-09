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
public sealed unsafe class WindowOcclusion(IGameWindows game, Configuration configuration)
{
    // Zeichnet unser Fenster etwas über seinen Rand hinaus, bleibt also unbeschnitten.
    private const float Margin = 64;

    private bool Enabled => configuration.GameWindowsAboveChat;

    /// <summary>Die Maus steht auf einem Spielfenster, das über unseren Fenstern liegt.</summary>
    public bool PointerOverGameWindow
    {
        get
        {
            if (!Enabled || game.Covering.Count == 0)
                return false;

            // Wer gerade etwas zieht oder anklickt, behält es in der Hand.
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsMouseDown(ImGuiMouseButton.Right))
                return false;

            var mouse = ImGui.GetMousePos() - ImGui.GetMainViewport().Pos;
            return game.Covering.Any(area => area.Contains(mouse.X, mouse.Y));
        }
    }

    /// <summary>Nach dem Zeichnen der Fenster, vor ImGui.Render aufrufen.</summary>
    /// <param name="names">Namen der Fenster samt allem, was darin liegt.</param>
    public void Apply(params string[] names)
    {
        if (!Enabled || game.Covering.Count == 0)
            return;

        var offset = ImGui.GetMainViewport().Pos;
        var covering = game.Covering
            .Select(area => new Area(area.Left + offset.X, area.Top + offset.Y, area.Right + offset.X, area.Bottom + offset.Y))
            .ToList();

        foreach (var name in names)
        {
            var window = ImGuiP.FindWindowByName(name);
            if (window.IsNull || !window.Active || window.Hidden)
                continue;

            var rect = new Area(
                window.Pos.X - Margin, window.Pos.Y - Margin,
                window.Pos.X + window.Size.X + Margin, window.Pos.Y + window.Size.Y + Margin);

            // Meist liegt nichts davor: dann bleibt alles, wie es ist.
            if (!covering.Any(area => area.Overlaps(rect)))
                continue;

            CutWindow(name, FreeSpace.Of(rect, covering));
        }
    }

    private static void CutWindow(string name, IReadOnlyList<Area> free)
    {
        var windows = ImGui.GetCurrentContext().Windows;
        var prefix = name + "/";

        for (var i = 0; i < windows.Size; i++)
        {
            var window = windows[i];
            var text = Marshal.PtrToStringUTF8((nint)window.Name);
            if (text != name && text?.StartsWith(prefix, StringComparison.Ordinal) != true)
                continue;

            if (window.Active && !window.DrawList.IsNull)
                Cut(window.DrawList, free);
        }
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
