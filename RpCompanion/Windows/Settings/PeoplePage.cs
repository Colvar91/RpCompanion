using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Das Verzeichnis: Profile anderer aufnehmen, nachschlagen und wo sie im Spiel erscheinen.</summary>
/// <param name="show">Öffnet das Profil einer Person.</param>
public sealed class PeoplePage(
    ProfileStore store, Configuration configuration, NameMask mask, Func<LoggedInCharacter?> character, Action<string, string?> show)
{
    // Was in der Zwischenablage gefunden wurde und noch bestätigt werden muss.
    private SharedProfile? offered;
    private ProfileCodeProblem problem;
    private string search = string.Empty;

    // Das Verzeichnis, wie es zuletzt sortiert wurde.
    private (int Version, string Search, IReadOnlyList<KnownPerson> People) found = (0, string.Empty, []);

    /// <summary>Womit die Suche hierher findet.</summary>
    public static string[] Keywords =>
    [
        L.PagePeople, L.PasteCode, L.InGameHeading, L.ShowProfileTip, L.ShowRpNames, L.ProfileInGameMenu, L.RelationLabel,
        L.NotesTab,
    ];

    public void Draw(SettingsUi ui)
    {
        DrawPaste(ui);
        DrawPeople(ui);
        DrawInGame(ui);
    }

    /// <summary>Ein Profil aus der Zwischenablage aufnehmen, erst nach einem Blick darauf, von wem es ist.</summary>
    private void DrawPaste(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.UserPlus, L.AddProfileHeading);
        if (!ui.Shows())
            return;

        if (offered is { } shared)
        {
            DrawOffer(ui, shared);
            return;
        }

        ui.Label(L.PasteCodeLabel, L.PasteCodeHint);
        ui.PlaceButton();
        if (ui.Button(L.PasteCode, FontAwesomeIcon.Paste, strong: true))
            (offered, problem) = ProfileCode.Read(ImGui.GetClipboardText());

        ui.AfterButton();
        if (problem != ProfileCodeProblem.None)
            ui.Note(L.CodeProblem(problem), FontAwesomeIcon.ExclamationTriangle);
    }

    private void DrawOffer(SettingsUi ui, SharedProfile shared)
    {
        var me = character();
        var isOwn = me?.Is(shared.Name, shared.World) == true;
        var known = store.Book.Find(shared.Name, shared.World)?.Profile is not null;

        // Der Code nennt den Charakter selbst; ob das stimmt, kann das Plugin nicht wissen.
        var name = mask.Enabled ? mask.Name(shared.Name) : shared.Profile.NameOr(shared.Name);
        ui.Label(name, $"{FullName(shared.Name, shared.World)}  ·  {L.ProfileFrom(shared.Date.ToString("d"))}");
        ui.Note(
            isOwn ? L.OfferIsOwn : known ? L.OfferReplaces : L.OfferCheckSender,
            isOwn || known ? FontAwesomeIcon.InfoCircle : FontAwesomeIcon.UserCheck);

        ui.PlaceButton();
        if (ui.Button(isOwn ? L.TakeAsOwn : L.TakeProfile, FontAwesomeIcon.Check, strong: true))
        {
            if (isOwn)
                store.Book.Add(me!.ContentId, shared.Profile);
            else
                store.Book.Take(shared);

            store.Save();
            offered = null;
            show(shared.Name, shared.World);
        }

        ImGui.SameLine(0, 8 * ImGuiHelpers.GlobalScale);
        if (ui.Button(L.DiscardProfile, FontAwesomeIcon.Times))
            offered = null;

        ui.AfterButton();
    }

    private void DrawPeople(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.AddressBook, L.DirectoryHeading);
        if (!ui.Shows())
            return;

        if (found.Version != store.Book.Version || found.Search != search)
            found = (store.Book.Version, search, [.. store.Book.People.Where(person => !person.IsEmpty && Matches(person))]);

        if (found.People.Count == 0 && search.Length == 0)
        {
            ui.Note(L.DirectoryEmpty, FontAwesomeIcon.InfoCircle);
            return;
        }

        // Nur eine Suche und keine Einstellung: Zu speichern gibt es hier nichts.
        ui.TextField(L.SearchPeople, search, 60, v => search = v);
        if (found.People.Count == 0)
            ui.Label(L.SearchNothing(search.Trim()));

        KnownPerson? forgotten = null;
        foreach (var person in found.People)
        {
            using var id = ImRaii.PushId($"{person.Name}@{person.World}");
            var name = mask.Enabled ? mask.Name(person.Name) : person.Profile?.NameOr(person.Name) ?? person.Name;
            if (ui.Link(name, Details(person)))
                show(person.Name, person.World);

            // Rechtsklick mit Strg, damit niemand aus Versehen Notizen verliert.
            if (!ImGui.IsItemHovered())
                continue;

            Theme.Tooltip(L.ForgetHint);
            if (ImGui.GetIO().KeyCtrl && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                forgotten = person;
        }

        if (forgotten is null)
            return;

        store.Book.Forget(forgotten);
        store.Save();
    }

    private bool Matches(KnownPerson person) => SettingsSearch.Matches(
        search, person.Name, person.World, person.Profile?.Name, person.Profile?.Title, person.Notes,
        person.Relation == Relation.None ? null : L.RelationName(person.Relation));

    private string Details(KnownPerson person)
    {
        var parts = new List<string> { FullName(person.Name, person.World) };
        if (person.Relation != Relation.None)
            parts.Add(L.RelationName(person.Relation));
        if (person.Profile is null)
            parts.Add(L.OnlyNotes);

        return string.Join("  ·  ", parts);
    }

    private string FullName(string name, string world) =>
        mask.Enabled ? mask.Name(name) : world.Length > 0 ? $"{name} ({world})" : name;

    private void DrawInGame(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Gamepad, L.InGameHeading);
        ui.Toggle(
            L.ShowProfileTip, configuration.ShowProfileTip, v => configuration.ShowProfileTip = v, L.ShowProfileTipHint);
        ui.Toggle(L.ShowRpNames, configuration.ShowRpNames, v => configuration.ShowRpNames = v, L.ShowRpNamesHint);
        ui.Toggle(
            L.ProfileInGameMenu, configuration.ProfileInGameMenu, v => configuration.ProfileInGameMenu = v,
            L.ProfileInGameMenuHint);
    }
}
