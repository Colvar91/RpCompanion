using System.Numerics;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Wendet <see cref="ScreenBounds"/> auf ein ImGui-Fenster an.</summary>
public static class ScreenClamp
{
    /// <summary>Vor dem Öffnen des Fensters aufrufen (PreDraw).</summary>
    public static void Apply(string windowName)
    {
        // Die Position enthält hier schon das Ziehen dieses Frames, dadurch ruckelt nichts.
        var window = ImGuiP.FindWindowByName(windowName);
        if (window.IsNull)
            return;

        var position = window.Pos;
        var clamped = ScreenBounds.Clamp(position, window.Size, Screens());
        if (clamped != position)
            ImGui.SetNextWindowPos(clamped);
    }

    /// <summary>Der Bildschirm, auf dem ein Fenster liegt.</summary>
    public static ScreenArea ScreenOf(Vector2 position, Vector2 size) =>
        ScreenBounds.ScreenOf(position, size, Screens());

    /// <summary>
    /// Mit "Fenster außerhalb des Spiels" (Dalamud) zählen alle Monitore, sonst nur
    /// das Spielfenster, denn außerhalb wäre nichts zu sehen.
    /// </summary>
    private static List<ScreenArea> Screens()
    {
        var screens = new List<ScreenArea>();

        if ((ImGui.GetIO().ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
        {
            var monitors = ImGui.GetPlatformIO().Monitors;
            for (var i = 0; i < monitors.Size; i++)
                screens.Add(new ScreenArea(monitors[i].MainPos, monitors[i].MainSize));
        }

        if (screens.Count == 0)
        {
            var viewport = ImGui.GetMainViewport();
            screens.Add(new ScreenArea(viewport.Pos, viewport.Size));
        }

        return screens;
    }
}
