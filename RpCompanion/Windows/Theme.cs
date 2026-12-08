using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace RpCompanion.Windows;

/// <summary>Das gemeinsame Aussehen aller Plugin-Fenster: Nachtblau mit warmem Orange und Gold.</summary>
public static class Theme
{
    public static readonly Vector4 Accent = new(0.90f, 0.47f, 0.20f, 1f);
    public static readonly Vector4 Gold = new(0.91f, 0.77f, 0.47f, 1f);
    public static readonly Vector4 Muted = new(0.55f, 0.54f, 0.62f, 1f);
    public static readonly Vector4 WindowBackground = new(0.075f, 0.070f, 0.105f, 0.97f);

    public const float WindowRounding = 9f;

    private static readonly (ImGuiCol Slot, Vector4 Color)[] Colors =
    [
        (ImGuiCol.WindowBg, WindowBackground),
        (ImGuiCol.ChildBg, new(0.035f, 0.033f, 0.055f, 0.45f)),
        (ImGuiCol.PopupBg, new(0.095f, 0.088f, 0.135f, 0.98f)),
        (ImGuiCol.Border, new(0.91f, 0.77f, 0.47f, 0.22f)),
        (ImGuiCol.Separator, new(0.91f, 0.77f, 0.47f, 0.25f)),
        (ImGuiCol.TitleBg, new(0.095f, 0.085f, 0.135f, 1f)),
        (ImGuiCol.TitleBgActive, new(0.165f, 0.135f, 0.205f, 1f)),
        (ImGuiCol.FrameBg, new(0.155f, 0.145f, 0.215f, 0.85f)),
        (ImGuiCol.FrameBgHovered, new(0.215f, 0.195f, 0.285f, 0.95f)),
        (ImGuiCol.FrameBgActive, new(0.250f, 0.220f, 0.320f, 1f)),
        (ImGuiCol.Button, new(0.200f, 0.180f, 0.275f, 0.90f)),
        (ImGuiCol.ButtonHovered, new(0.62f, 0.34f, 0.19f, 0.90f)),
        (ImGuiCol.ButtonActive, new(0.80f, 0.42f, 0.19f, 1f)),
        (ImGuiCol.Header, new(0.62f, 0.34f, 0.19f, 0.55f)),
        (ImGuiCol.HeaderHovered, new(0.62f, 0.34f, 0.19f, 0.75f)),
        (ImGuiCol.HeaderActive, new(0.80f, 0.42f, 0.19f, 0.90f)),
        (ImGuiCol.Tab, new(0.135f, 0.125f, 0.190f, 0.85f)),
        (ImGuiCol.TabHovered, new(0.80f, 0.43f, 0.20f, 0.90f)),
        (ImGuiCol.TabActive, new(0.58f, 0.31f, 0.18f, 1f)),
        (ImGuiCol.TabUnfocused, new(0.125f, 0.115f, 0.175f, 0.75f)),
        (ImGuiCol.TabUnfocusedActive, new(0.42f, 0.25f, 0.18f, 1f)),
        (ImGuiCol.CheckMark, new(1.00f, 0.62f, 0.30f, 1f)),
        (ImGuiCol.SliderGrab, new(0.80f, 0.43f, 0.20f, 1f)),
        (ImGuiCol.SliderGrabActive, new(1.00f, 0.58f, 0.28f, 1f)),
        (ImGuiCol.ScrollbarBg, new(0f, 0f, 0f, 0f)),
        (ImGuiCol.ScrollbarGrab, new(0.30f, 0.27f, 0.40f, 0.80f)),
        (ImGuiCol.ScrollbarGrabHovered, new(0.42f, 0.37f, 0.52f, 0.90f)),
        (ImGuiCol.ResizeGrip, new(0.91f, 0.77f, 0.47f, 0.15f)),
        (ImGuiCol.ResizeGripHovered, new(0.91f, 0.77f, 0.47f, 0.55f)),
        (ImGuiCol.TextSelectedBg, new(0.80f, 0.43f, 0.20f, 0.45f)),
    ];

    private const int StyleVars = 11;

    public static void Push()
    {
        var scale = ImGuiHelpers.GlobalScale;

        foreach (var (slot, color) in Colors)
            ImGui.PushStyleColor(slot, color);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, WindowRounding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 7f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 7f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 8f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 5f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.TabRounding, 6f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(9f, 9f) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(9f, 5f) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8f, 6f) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 10f * scale);
    }

    public static void Pop()
    {
        ImGui.PopStyleVar(StyleVars);
        ImGui.PopStyleColor(Colors.Length);
    }

    /// <summary>Umbrechender Text; Spielereingaben werden nie als Format-String gelesen.</summary>
    public static void Wrapped(string text)
    {
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    /// <summary>Goldene Überschrift mit Trennlinie.</summary>
    public static void Heading(string text)
    {
        ImGui.Spacing();
        ImGui.TextColored(Gold, text);
        ImGui.Separator();
        ImGui.Spacing();
    }
}

/// <summary>Basis aller Fenster: wendet das Design an.</summary>
public abstract class ThemedWindow(string name) : Window(name)
{
    // PreDraw/PostDraw, weil Rundungen und Ränder schon beim Öffnen des Fensters gelten müssen.
    public override void PreDraw()
    {
        // Festgestellt wird nur über unsere eigene Option. Ein von Dalamud gemerktes
        // "angeheftet" oder "durchklickbar" ließe sich ohne Titelleiste nicht mehr lösen.
        AllowPinning = false;
        AllowClickthrough = false;
        IsPinned = false;
        IsClickthrough = false;

        ScreenClamp.Apply(WindowName);
        Theme.Push();
    }

    public override void PostDraw() => Theme.Pop();
}
