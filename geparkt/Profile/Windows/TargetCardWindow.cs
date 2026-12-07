using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Kleine Karte zum anvisierten Spieler. Erscheint von selbst, wenn es ein Profil
/// oder eine Notiz gibt, sonst auf Wunsch über /rpziel.
/// </summary>
public sealed class TargetCardWindow : ThemedWindow
{
    private readonly ProfileStore store;
    private readonly CharacterService characters;
    private readonly Configuration configuration;
    private readonly ProfileViewWindow viewer;

    // Für diesen Spieler wurde die Karte ausdrücklich angefordert.
    private CharacterId? requested;

    public TargetCardWindow(
        ProfileStore store,
        CharacterService characters,
        Configuration configuration,
        ProfileViewWindow viewer)
        : base("Ziel###RpCompanionTargetCard")
    {
        this.store = store;
        this.characters = characters;
        this.configuration = configuration;
        this.viewer = viewer;

        Flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoFocusOnAppearing;
        Position = new Vector2(100, 100);
        PositionCondition = ImGuiCond.FirstUseEver;

        // Immer "offen"; ob sie zu sehen ist, entscheidet DrawConditions.
        IsOpen = true;
        ShowCloseButton = false;
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
    }

    /// <returns>false, wenn gerade kein Spieler anvisiert ist.</returns>
    public bool ShowForTarget()
    {
        requested = characters.Target;
        return requested is not null;
    }

    public override bool DrawConditions()
    {
        if (characters.Target is not { } target)
        {
            requested = null;
            return false;
        }

        if (requested == target)
            return true;

        return configuration.ShowTargetCard
            && (KnownProfile(target) is not null || store.NoteFor(target).Length > 0);
    }

    public override void Draw()
    {
        if (characters.Target is not { } target)
            return;

        // Breite festlegen, damit umbrechender Text bei Auto-Größe nicht zusammenfällt.
        var width = ImGui.GetFontSize() * 20;
        ImGui.Dummy(new Vector2(width, 0));

        var profile = KnownProfile(target);
        ImGui.TextUnformatted(
            profile is { DisplayName.Length: > 0 } ? profile.DisplayName : target.Name);
        ImGui.TextDisabled($"{target.Name} ({target.World})");

        if (profile is null)
        {
            ImGui.TextDisabled("Kein Profil bekannt.");
        }
        else
        {
            ImGui.TextColored(ProfileUi.StatusColor(profile.Status), ProfileUi.StatusLabel(profile.Status));
            if (profile.Currently.Length > 0)
                ProfileUi.Wrapped(profile.Currently);

            ProfileUi.Glances(profile);
            if (ImGui.Button("Ganzes Profil"))
                viewer.Show(profile);
        }

        ImGui.Separator();
        ImGui.TextDisabled("Meine Notiz (nur für mich)");

        var note = store.NoteFor(target);
        using var id = Dalamud.Interface.Utility.Raii.ImRaii.PushId(target.Key);
        if (ImGui.InputTextMultiline("##note", ref note, 4000, new Vector2(width, ImGui.GetTextLineHeight() * 4)))
        {
            store.SetNote(target, note);
            requested = target; // Beim Leeren der Notiz nicht mitten im Tippen verschwinden.
        }
    }

    // Profile anderer Spieler kommen erst mit dem Netzwerk-Sync; bis dahin nur die eigenen.
    private CharacterProfile? KnownProfile(CharacterId target) => store.ActiveFor(target);
}
