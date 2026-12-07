using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Gemeinsame Bausteine der Profilfenster.</summary>
public static class ProfileUi
{
    public static string StatusLabel(RpStatus status) => status switch
    {
        RpStatus.InCharacter => "IC – im Charakter",
        RpStatus.LookingForRp => "Suche Rollenspiel",
        RpStatus.DoNotDisturb => "Bitte nicht stören",
        _ => "OOC – außerhalb",
    };

    public static string StatusShort(RpStatus status) => status switch
    {
        RpStatus.InCharacter => "IC",
        RpStatus.LookingForRp => "Suche RP",
        RpStatus.DoNotDisturb => "Stören: nein",
        _ => "OOC",
    };

    public static Vector4 StatusColor(RpStatus status) => status switch
    {
        RpStatus.InCharacter => new Vector4(0.45f, 0.90f, 0.45f, 1f),
        RpStatus.LookingForRp => new Vector4(0.45f, 0.80f, 1.00f, 1f),
        RpStatus.DoNotDisturb => ChatColors.Error,
        _ => new Vector4(0.75f, 0.75f, 0.75f, 1f),
    };

    /// <summary>Umbrechender Text; Spielereingaben werden nie als Format-String gelesen.</summary>
    public static void Wrapped(string text)
    {
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    /// <summary>Die gefüllten "Erster Blick"-Einträge als Knöpfe mit Tooltip.</summary>
    public static void Glances(CharacterProfile profile)
    {
        var first = true;
        for (var i = 0; i < profile.Glances.Count; i++)
        {
            var glance = profile.Glances[i];
            if (glance.IsEmpty)
                continue;

            var title = string.IsNullOrWhiteSpace(glance.Title) ? $"Blick {i + 1}" : glance.Title;

            if (!first)
            {
                ImGui.SameLine();
                var needed = ImGui.CalcTextSize(title).X + ImGui.GetStyle().FramePadding.X * 2;
                if (ImGui.GetContentRegionAvail().X < needed)
                    ImGui.NewLine();
            }

            first = false;
            ImGui.SmallButton($"{title}##glance{i}");

            if (ImGui.IsItemHovered() && !string.IsNullOrWhiteSpace(glance.Text))
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.PushTextWrapPos(ImGui.GetFontSize() * 25);
                ImGui.TextUnformatted(glance.Text);
                ImGui.PopTextWrapPos();
            }
        }
    }
}
