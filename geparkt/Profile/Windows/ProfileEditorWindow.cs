using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Eigene Profile anlegen und bearbeiten.</summary>
public sealed class ProfileEditorWindow : ThemedWindow
{
    private const int ShortText = 200;
    private const int LongText = 20000;

    private static readonly (string Left, string Right)[] TraitPresets =
    [
        ("Chaotisch", "Gesetzestreu"),
        ("Zurückhaltend", "Kontaktfreudig"),
        ("Vorsichtig", "Impulsiv"),
        ("Sanft", "Grob"),
        ("Ehrlich", "Verschlagen"),
        ("Selbstlos", "Eigennützig"),
        ("Nachtragend", "Verzeihend"),
        ("Abergläubisch", "Nüchtern"),
    ];

    private readonly ProfileStore store;
    private readonly CharacterService characters;
    private readonly ProfileViewWindow viewer;

    private Guid selectedId;

    public ProfileEditorWindow(ProfileStore store, CharacterService characters, ProfileViewWindow viewer)
        : base("RP-Profile###RpCompanionProfileEditor")
    {
        this.store = store;
        this.characters = characters;
        this.viewer = viewer;

        Size = new Vector2(680, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(540, 360),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public override void OnOpen()
    {
        // Mit dem Profil beginnen, das der Charakter gerade benutzt.
        if (store.ActiveFor(characters.Own) is { } active)
            selectedId = active.Id;
    }

    public override void OnClose() => store.Flush();

    public override void Draw()
    {
        var selected = store.Profiles.FirstOrDefault(profile => profile.Id == selectedId)
            ?? store.Profiles.FirstOrDefault();

        // Vor der Liste festhalten, damit ein Klick darin nicht wieder überschrieben wird.
        if (selected is not null)
            selectedId = selected.Id;

        using (var list = ImRaii.Child("##profiles", new Vector2(170 * ImGuiHelpers.GlobalScale, 0), true))
        {
            if (list.Success)
                DrawList(selected);
        }

        ImGui.SameLine();

        using var details = ImRaii.Child("##profile", Vector2.Zero, false);
        if (!details.Success)
            return;

        if (selected is null)
        {
            ProfileUi.Wrapped("Noch kein Profil. Lege links mit \"+ Neues Profil\" eines an.");
            return;
        }

        // Eigene ID je Profil, damit Eingabefelder nicht den Text eines anderen behalten.
        using var id = ImRaii.PushId(selected.Id.ToString());
        DrawHeader(selected);
        DrawSections(selected);
    }

    private void DrawList(CharacterProfile? selected)
    {
        if (ImGui.Button("+ Neues Profil"))
        {
            var created = store.Create();
            selectedId = created.Id;

            // Das erste Profil eines Charakters wird gleich verwendet.
            if (characters.Own is { } own && store.ActiveFor(own) is null)
                store.SetActive(own, created);
        }

        ImGui.Separator();

        var activeId = store.ActiveFor(characters.Own)?.Id;
        foreach (var profile in store.Profiles)
        {
            var marker = profile.Id == activeId ? "* " : string.Empty;
            if (ImGui.Selectable($"{marker}{profile.ProfileName}###{profile.Id}", profile.Id == selected?.Id))
                selectedId = profile.Id;
        }
    }

    private void DrawHeader(CharacterProfile profile)
    {
        if (characters.Own is { } own)
        {
            var isActive = store.ActiveFor(own)?.Id == profile.Id;
            if (ImGui.Checkbox($"Für {own.Name} verwenden", ref isActive))
                store.SetActive(own, isActive ? profile : null);
        }
        else
        {
            ImGui.TextDisabled("Nicht eingeloggt: Profil kann keinem Charakter zugeordnet werden.");
        }

        if (ImGui.Button("Vorschau"))
            viewer.Show(profile);

        ImGui.SameLine();
        if (ImGui.Button("Duplizieren"))
            selectedId = store.Duplicate(profile).Id;

        ImGui.SameLine();

        // Strg verhindert versehentliches Löschen.
        using (ImRaii.Disabled(!ImGui.GetIO().KeyCtrl))
        {
            if (ImGui.Button("Löschen (Strg)"))
                store.Delete(profile);
        }

        ImGui.Separator();
    }

    private void DrawSections(CharacterProfile profile)
    {
        using var tabs = ImRaii.TabBar("##sections");
        if (!tabs.Success)
            return;

        Section("Merkmale", () => DrawCharacteristics(profile));
        Section("Persönlichkeit", () => DrawTraits(profile));
        Section("Erster Blick", () => DrawGlances(profile));
        Section("Über", () =>
        {
            LongField(profile, "Aussehen", profile.Appearance, value => profile.Appearance = value);
            LongField(profile, "Geschichte", profile.Biography, value => profile.Biography = value);
        });
        Section("Aktuell und OOC", () => DrawCurrent(profile));

        static void Section(string label, Action draw)
        {
            using var tab = ImRaii.TabItem(label);
            if (!tab.Success)
                return;

            using var body = ImRaii.Child("##body", Vector2.Zero, false);
            if (body.Success)
                draw();
        }
    }

    private void DrawCharacteristics(CharacterProfile profile)
    {
        Field(profile, "Profilname (nur für dich)", profile.ProfileName, value => profile.ProfileName = value);
        ImGui.Spacing();
        Field(profile, "Anrede/Titel", profile.Title, value => profile.Title = value);
        Field(profile, "Vorname", profile.FirstName, value => profile.FirstName = value);
        Field(profile, "Nachname", profile.LastName, value => profile.LastName = value);
        Field(profile, "Voller Titel", profile.FullTitle, value => profile.FullTitle = value);
        ImGui.Spacing();
        Field(profile, "Volk", profile.Race, value => profile.Race = value);
        Field(profile, "Beruf", profile.Occupation, value => profile.Occupation = value);
        Field(profile, "Alter", profile.Age, value => profile.Age = value);
        Field(profile, "Größe", profile.Height, value => profile.Height = value);
        Field(profile, "Statur", profile.BodyShape, value => profile.BodyShape = value);
        Field(profile, "Augenfarbe", profile.EyeColor, value => profile.EyeColor = value);
        Field(profile, "Geburtsort", profile.Birthplace, value => profile.Birthplace = value);
        Field(profile, "Wohnort", profile.Residence, value => profile.Residence = value);
        Field(profile, "Beziehungsstatus", profile.Relationship, value => profile.Relationship = value);

        ImGui.Spacing();
        ImGui.TextUnformatted("Eigene Felder");

        ProfileField? remove = null;
        for (var i = 0; i < profile.AdditionalFields.Count; i++)
        {
            var field = profile.AdditionalFields[i];
            using var id = ImRaii.PushId(i);
            var width = ImGui.GetContentRegionAvail().X;

            var name = field.Name;
            ImGui.SetNextItemWidth(width * 0.3f);
            if (ImGui.InputTextWithHint("##name", "Bezeichnung", ref name, ShortText))
            {
                field.Name = name;
                store.Touch(profile);
            }

            ImGui.SameLine();
            var value = field.Value;
            ImGui.SetNextItemWidth(width * 0.55f);
            if (ImGui.InputTextWithHint("##value", "Wert", ref value, ShortText))
            {
                field.Value = value;
                store.Touch(profile);
            }

            ImGui.SameLine();
            if (ImGui.Button("X"))
                remove = field;
        }

        if (remove is not null)
        {
            profile.AdditionalFields.Remove(remove);
            store.Touch(profile);
        }

        if (ImGui.Button("+ Feld"))
        {
            profile.AdditionalFields.Add(new ProfileField());
            store.Touch(profile);
        }
    }

    private void DrawTraits(CharacterProfile profile)
    {
        PersonalityTrait? remove = null;
        for (var i = 0; i < profile.Traits.Count; i++)
        {
            var trait = profile.Traits[i];
            using var id = ImRaii.PushId(i);
            var width = ImGui.GetContentRegionAvail().X;

            var left = trait.Left;
            ImGui.SetNextItemWidth(width * 0.25f);
            if (ImGui.InputTextWithHint("##left", "links", ref left, ShortText))
            {
                trait.Left = left;
                store.Touch(profile);
            }

            ImGui.SameLine();
            var value = trait.Value;
            ImGui.SetNextItemWidth(width * 0.35f);
            if (ImGui.SliderInt("##value", ref value, 0, PersonalityTrait.Maximum, string.Empty))
            {
                trait.Value = value;
                store.Touch(profile);
            }

            ImGui.SameLine();
            var right = trait.Right;
            ImGui.SetNextItemWidth(width * 0.25f);
            if (ImGui.InputTextWithHint("##right", "rechts", ref right, ShortText))
            {
                trait.Right = right;
                store.Touch(profile);
            }

            ImGui.SameLine();
            if (ImGui.Button("X"))
                remove = trait;
        }

        if (remove is not null)
        {
            profile.Traits.Remove(remove);
            store.Touch(profile);
        }

        if (ImGui.Button("+ Eigenschaft"))
            ImGui.OpenPopup("##traits");

        using var popup = ImRaii.Popup("##traits");
        if (!popup.Success)
            return;

        if (ImGui.Selectable("Eigene"))
            AddTrait(string.Empty, string.Empty);

        ImGui.Separator();
        foreach (var (left, right) in TraitPresets)
        {
            if (ImGui.Selectable($"{left} – {right}"))
                AddTrait(left, right);
        }

        void AddTrait(string left, string right)
        {
            profile.Traits.Add(new PersonalityTrait { Left = left, Right = right });
            store.Touch(profile);
        }
    }

    private void DrawGlances(CharacterProfile profile)
    {
        ProfileUi.Wrapped("Was fällt anderen sofort auf? Leere Plätze werden nicht angezeigt.");
        profile.EnsureGlanceSlots();

        for (var i = 0; i < profile.Glances.Count; i++)
        {
            var glance = profile.Glances[i];
            using var id = ImRaii.PushId(i);

            ImGui.Spacing();
            var title = glance.Title;
            ImGui.SetNextItemWidth(-1);
            if (ImGui.InputTextWithHint("##title", $"Blick {i + 1}: Überschrift", ref title, 60))
            {
                glance.Title = title;
                store.Touch(profile);
            }

            var text = glance.Text;
            ImGui.SetNextItemWidth(-1);
            if (ImGui.InputTextWithHint("##text", "Beschreibung", ref text, 600))
            {
                glance.Text = text;
                store.Touch(profile);
            }
        }
    }

    private void DrawCurrent(CharacterProfile profile)
    {
        using (var combo = ImRaii.Combo("Status", ProfileUi.StatusLabel(profile.Status)))
        {
            if (combo.Success)
            {
                foreach (var status in Enum.GetValues<RpStatus>())
                {
                    if (ImGui.Selectable(ProfileUi.StatusLabel(status), status == profile.Status))
                    {
                        profile.Status = status;
                        store.Touch(profile);
                    }
                }
            }
        }

        LongField(profile, "Aktuell (im Charakter)", profile.Currently, value => profile.Currently = value);
        LongField(profile, "Aktuell (OOC)", profile.OocCurrently, value => profile.OocCurrently = value);
        LongField(profile, "OOC-Informationen und RP-Vorlieben", profile.OocInfo, value => profile.OocInfo = value);
    }

    private void Field(CharacterProfile profile, string label, string current, Action<string> apply)
    {
        var value = current;
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X * 0.6f);
        if (ImGui.InputText(label, ref value, ShortText))
        {
            apply(value);
            store.Touch(profile);
        }
    }

    private void LongField(CharacterProfile profile, string label, string current, Action<string> apply)
    {
        ImGui.Spacing();
        ImGui.TextUnformatted(label);

        var value = current;
        var size = new Vector2(-1, ImGui.GetTextLineHeight() * 6);
        if (ImGui.InputTextMultiline($"##{label}", ref value, LongText, size))
        {
            apply(value);
            store.Touch(profile);
        }

        // ImGui bricht im Eingabefeld nicht um, deshalb darunter die umbrochene Fassung.
        if (value.Length > 0 && ImGui.TreeNode($"Umbrochen lesen##{label}"))
        {
            ProfileUi.Wrapped(value);
            ImGui.TreePop();
        }
    }
}
