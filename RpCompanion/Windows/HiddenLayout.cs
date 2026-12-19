using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace RpCompanion.Windows;

/// <summary>
/// Zeichnet etwas unsichtbar, um vorab zu wissen, wie hoch es wird. ImGui kennt die Höhe
/// neuer Zeilen sonst erst ein Bild später; die Ansicht stünde solange falsch.
/// </summary>
public static class HiddenLayout
{
    /// <param name="width">Breite, in der umbrochen wird.</param>
    public static void Run(float width, Action draw)
    {
        if (width <= 0)
            return;

        var cursor = ImGui.GetCursorPos();
        using (ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero))
        {
            using var child = ImRaii.Child(
                "##hiddenlayout",
                new Vector2(width, 1),
                false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoInputs
                    | ImGuiWindowFlags.NoSavedSettings);

            if (child.Success)
            {
                // Unter den sichtbaren Streifen, damit nichts davon zu sehen ist.
                ImGui.SetCursorPosY(8);
                draw();
            }
        }

        ImGui.SetCursorPos(cursor);
    }
}
