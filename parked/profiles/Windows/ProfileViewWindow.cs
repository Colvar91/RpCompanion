using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Nur-Lese-Ansicht eines Profils, so wie andere es sehen sollen.</summary>
public sealed class ProfileViewWindow : ThemedWindow
{
    private CharacterProfile? profile;

    public ProfileViewWindow()
        : base("RP-Profil###RpCompanionProfileView")
    {
        Size = new Vector2(460, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 300),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public void Show(CharacterProfile shown)
    {
        profile = shown;
        IsOpen = true;
        BringToFront();
    }

    public override bool DrawConditions() => profile is not null;

    public override void Draw()
    {
        var shown = profile!;
        var name = shown.DisplayName.Length > 0 ? shown.DisplayName : shown.ProfileName;

        ImGui.SetWindowFontScale(1.3f);
        ProfileUi.Wrapped(name);
        ImGui.SetWindowFontScale(1f);

        if (shown.FullTitle.Length > 0)
            ImGui.TextDisabled(shown.FullTitle);

        ImGui.TextColored(ProfileUi.StatusColor(shown.Status), ProfileUi.StatusLabel(shown.Status));
        ProfileUi.Glances(shown);

        Section("Aktuell", shown.Currently);
        Section("Aktuell (OOC)", shown.OocCurrently);
        DrawCharacteristics(shown);
        DrawTraits(shown);
        Section("Aussehen", shown.Appearance);
        Section("Geschichte", shown.Biography);
        Section("OOC-Informationen", shown.OocInfo);
    }

    private static void Section(string title, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        ImGui.Spacing();
        ImGui.TextColored(Theme.Gold, title);
        ImGui.Separator();
        ProfileUi.Wrapped(text);
    }

    private static void DrawCharacteristics(CharacterProfile shown)
    {
        (string Label, string Value)[] rows =
        [
            ("Volk", shown.Race),
            ("Beruf", shown.Occupation),
            ("Alter", shown.Age),
            ("Größe", shown.Height),
            ("Statur", shown.BodyShape),
            ("Augenfarbe", shown.EyeColor),
            ("Geburtsort", shown.Birthplace),
            ("Wohnort", shown.Residence),
            ("Beziehungsstatus", shown.Relationship),
            .. shown.AdditionalFields.Select(field => (field.Name, field.Value)),
        ];

        var filled = rows.Where(row => !string.IsNullOrWhiteSpace(row.Value)).ToList();
        if (filled.Count == 0)
            return;

        ImGui.Spacing();
        ImGui.TextColored(Theme.Gold, "Merkmale");
        ImGui.Separator();

        using var table = ImRaii.Table("##characteristics", 2);
        if (!table.Success)
            return;

        ImGui.TableSetupColumn("Merkmal", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 9);
        ImGui.TableSetupColumn("Wert", ImGuiTableColumnFlags.WidthStretch);

        foreach (var (label, value) in filled)
        {
            ImGui.TableNextColumn();
            ImGui.TextDisabled(label);
            ImGui.TableNextColumn();
            ProfileUi.Wrapped(value);
        }
    }

    private static void DrawTraits(CharacterProfile shown)
    {
        if (shown.Traits.Count == 0)
            return;

        ImGui.Spacing();
        ImGui.TextColored(Theme.Gold, "Persönlichkeit");
        ImGui.Separator();

        foreach (var trait in shown.Traits)
        {
            ImGui.TextUnformatted(trait.Left);
            ImGui.SameLine(ImGui.GetFontSize() * 9);
            ImGui.ProgressBar(
                (float)trait.Value / PersonalityTrait.Maximum,
                new Vector2(ImGui.GetFontSize() * 9, ImGui.GetTextLineHeight()),
                string.Empty);
            ImGui.SameLine();
            ImGui.TextUnformatted(trait.Right);
        }
    }
}
