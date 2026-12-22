using Dalamud.Bindings.ImGui;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Schalter und Regler der Chat-Reichweite, in den Einstellungen und im Chat gleich.</summary>
public sealed class ChatRangeControls(Configuration configuration, Action saveConfiguration, RangeCircle circle)
{
    /// <summary>Den Kreis weiter zeigen, etwa solange ein Fenster mit den Reglern offen ist.</summary>
    public void ShowCircle() => circle.Preview();

    /// <summary>Solange man hier etwas einstellt, zeigt der Kreis die Reichweite.</summary>
    public void Draw()
    {
        var limit = configuration.LimitChatRange;
        if (ImGui.Checkbox(L.LimitChatRange, ref limit))
        {
            configuration.LimitChatRange = limit;
            saveConfiguration();
            circle.Preview();
        }

        var yalms = ChatRange.Clamp(configuration.ChatRangeYalms);
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.SliderInt(L.ChatRangeSlider, ref yalms, ChatRange.Smallest, ChatRange.Largest, L.RangeFormat,
                ImGuiSliderFlags.AlwaysClamp))
        {
            configuration.ChatRangeYalms = yalms;
        }

        if (ImGui.IsItemActive() || ImGui.IsItemHovered())
            circle.Preview();
        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        var show = configuration.ShowRangeCircle;
        if (ImGui.Checkbox(L.ShowRangeCircle, ref show))
        {
            configuration.ShowRangeCircle = show;
            saveConfiguration();
            circle.Preview();
        }
    }
}
