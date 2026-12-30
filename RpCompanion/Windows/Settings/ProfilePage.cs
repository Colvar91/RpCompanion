using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Seite zum Bearbeiten der eigenen Profile; je Charakter kann es mehrere geben.</summary>
/// <param name="show">Zeigt das Profil, wie andere es sehen.</param>
public sealed class ProfilePage(ProfileStore store, Func<LoggedInCharacter?> character, Action show)
{
    private const long CopiedMs = 2500;

    private enum Part
    {
        General,
        Fields,
        Description,
        Glances,
        Traits,
    }

    // Je Textfeld eines; mit einem anderen Profil sind es andere Felder.
    private readonly Dictionary<string, WrappedTextBox> boxes = [];
    private Guid boxesFor;
    private Part part;
    private long copiedAt = long.MinValue / 2;

    /// <summary>Womit die Suche hierher findet.</summary>
    public static string[] Keywords =>
    [
        L.PageProfile, L.ProfileName, L.ProfileTitle, L.NameColorLabel, L.CurrentlyLabel, L.OutOfCharacterLabel,
        L.GlancesHeading, L.TraitsHeading, L.CopyCode,
        .. Enum.GetValues<ProfileField>().Select(L.FieldName),
        .. Enum.GetValues<ProfileSection>().Select(L.SectionName),
    ];

    public void Draw(SettingsUi ui)
    {
        if (character() is not { } me)
        {
            using var card = ui.BeginCard(FontAwesomeIcon.IdCard, L.PageProfile);
            ui.Note(L.ProfileNeedsLogin, FontAwesomeIcon.InfoCircle);
            return;
        }

        var own = store.Book.ActiveOf(me.ContentId) ?? store.Book.Add(me.ContentId, new CharacterProfile());
        if (boxesFor != own.Id)
        {
            boxesFor = own.Id;
            boxes.Clear();
        }

        using var id = ImRaii.PushId(own.Id.ToString());
        DrawParts(ui);
        switch (part)
        {
            case Part.Fields:
                DrawFields(ui, own.Profile);
                break;
            case Part.Description:
                DrawDescription(ui, own.Profile);
                break;
            case Part.Glances:
                DrawGlances(ui, own.Profile);
                break;
            case Part.Traits:
                DrawTraits(ui, own.Profile);
                break;
            default:
                DrawProfiles(ui, me, own);
                DrawName(ui, own.Profile, me);
                DrawStatus(ui, own.Profile);
                break;
        }
    }

    /// <summary>Die Abschnitte des Profils nebeneinander, der gewählte ist unterstrichen.</summary>
    private void DrawParts(SettingsUi ui)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var height = ImGui.GetTextLineHeight() + 14 * scale;
        var draw = ImGui.GetWindowDrawList();
        draw.AddLine(
            start + new Vector2(0, height), start + new Vector2(width, height), SettingsUi.Color(Theme.Gold, 0.15f), scale);

        var x = start.X;
        foreach (var choice in Enum.GetValues<Part>())
        {
            using var id = ImRaii.PushId((int)choice);
            var name = Name(choice);
            var size = new Vector2(ImGui.CalcTextSize(name).X + 22 * scale, height);
            ImGui.SetCursorScreenPos(new Vector2(x, start.Y));
            if (ImGui.InvisibleButton("##part", size))
                part = choice;

            if (ImGui.IsItemHovered())
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

            var on = ui.Motion.To(ImGui.GetID("on"), choice == part);
            var hover = ui.Motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered());
            SettingsUi.Text(
                new Vector2(x + 11 * scale, start.Y + 6 * scale),
                Vector4.Lerp(Vector4.Lerp(Theme.Muted, Vector4.One, hover), Theme.Gold, on), name);
            if (on > 0)
            {
                var half = size.X / 2 * on;
                draw.AddRectFilled(
                    new Vector2(x + size.X / 2 - half, start.Y + height - 2 * scale),
                    new Vector2(x + size.X / 2 + half, start.Y + height), SettingsUi.Color(Theme.Accent), scale);
            }

            x += size.X;
        }

        ImGui.SetCursorScreenPos(start + new Vector2(0, height + 8 * scale));

        static string Name(Part part) => part switch
        {
            Part.Fields => L.FieldsHeading,
            Part.Description => L.DescriptionHeading,
            Part.Glances => L.GlancesHeading,
            Part.Traits => L.TraitsHeading,
            _ => L.PageGeneral,
        };
    }

    // ---- Allgemein ----

    /// <summary>Welches Profil gilt, dazu Ansehen, Weitergeben und Löschen.</summary>
    private void DrawProfiles(SettingsUi ui, LoggedInCharacter me, OwnProfile own)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.IdCard, L.ProfilesHeading);
        if (!ui.Shows())
            return;

        var all = store.Book.OwnOf(me.ContentId);
        ui.Label(L.ProfilesLabel, L.ProfilesHint);
        var clicked = ui.Chips(
            "profiles",
            [
                .. all.Select(profile => new Chip(
                    ProfileTip.Shorten(profile.Profile.NameOr(me.Name)), profile == own, ProfileStyle.NameColor(profile.Profile.Color))),
                new Chip(L.NewProfile, false),
            ]);
        if (clicked >= 0)
        {
            if (clicked < all.Count)
                store.Book.Activate(all[clicked]);
            else
                store.Book.Add(me.ContentId, new CharacterProfile());

            store.Save();
        }

        ui.PlaceButton();
        var gap = 8 * ImGuiHelpers.GlobalScale;
        if (ui.Button(L.ShowProfile, FontAwesomeIcon.Eye, strong: true))
            show();

        ImGui.SameLine(0, gap);
        var copied = Environment.TickCount64 - copiedAt < CopiedMs;
        if (ui.Button(
                copied ? L.CodeCopied : L.CopyCode, copied ? FontAwesomeIcon.Check : FontAwesomeIcon.ShareAlt,
                enabled: !own.Profile.IsEmpty && me.World.Length > 0)
            && ProfileWindow.CopyCode(store, me))
        {
            copiedAt = Environment.TickCount64;
        }

        // Strg verhindert, dass ein Fehlklick das Profil löscht.
        ImGui.SameLine(0, gap);
        if (ui.Button(L.DeleteProfile, FontAwesomeIcon.Trash, enabled: ImGui.GetIO().KeyCtrl))
        {
            store.Book.Remove(own);
            store.Save();
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            Theme.Tooltip(L.DeleteHint);

        ui.AfterButton();
        ui.Note(L.ProfileSharingHint, FontAwesomeIcon.InfoCircle);
    }

    private void DrawName(SettingsUi ui, CharacterProfile profile, LoggedInCharacter me)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Signature, L.NameHeading);
        ui.TextField(
            L.ProfileName, profile.Name, CharacterProfile.NameLimit, v => profile.Name = v, L.ProfileNameHint(me.Name));
        ui.TextField(L.ProfileTitle, profile.Title, CharacterProfile.TitleLimit, v => profile.Title = v, L.ProfileTitleHint);
        if (ui.Shows(L.NameColorLabel))
        {
            ui.Label(L.NameColorLabel);
            DrawColors(ui, profile);
        }
    }

    /// <summary>Fertige Farben als Punkte, dahinter die eigene; der erste Punkt ist die übliche.</summary>
    private void DrawColors(SettingsUi ui, CharacterProfile profile)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = 28 * scale;
        var min = ui.Canvas(side);
        var after = ImGui.GetCursorScreenPos();
        var preset = profile.Color is null || ProfileStyle.NameColors.Contains(profile.Color.Value);

        for (var i = 0; i <= ProfileStyle.NameColors.Count; i++)
        {
            using var id = ImRaii.PushId(i);
            var own = i == ProfileStyle.NameColors.Count;
            var color = own ? profile.Color ?? ProfileStyle.NameColors[0] : ProfileStyle.NameColors[i];
            var on = own ? !preset : (profile.Color ?? ProfileStyle.NameColors[0]) == color;
            ImGui.SetCursorScreenPos(min + new Vector2(i * (side + 4 * scale), 0));
            var clicked = ImGui.InvisibleButton("##color", new Vector2(side));
            var hovered = ImGui.IsItemHovered();
            if (hovered)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

            var chosen = ui.Motion.To(ImGui.GetID("on"), on);
            var hover = ui.Motion.To(ImGui.GetID("hover"), hovered);
            var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
            var draw = ImGui.GetWindowDrawList();
            if (chosen > 0.01f)
                draw.AddCircle(center, 12.5f * scale, SettingsUi.Color(Vector4.One, 0.85f * chosen), 0, 1.5f * scale);

            var radius = (8.5f + 1f * hover) * scale;
            if (own && preset)
                SettingsUi.Icon(center, FontAwesomeIcon.EyeDropper, Vector4.Lerp(Theme.Muted, Vector4.One, hover));
            else
                draw.AddCircleFilled(center, radius, SettingsUi.Color(ProfileStyle.FromRgb(color)));

            if (own)
            {
                if (hovered)
                    Theme.Tooltip(L.OwnColor);
                if (clicked)
                    ImGui.OpenPopup("##picker");

                DrawPicker(profile, color);
            }
            else if (clicked)
            {
                profile.Color = i == 0 ? null : color;
                store.Save();
            }
        }

        ImGui.SetCursorScreenPos(after);
    }

    private void DrawPicker(CharacterProfile profile, int color)
    {
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(8, 6) * ImGuiHelpers.GlobalScale);
        using var popup = ImRaii.Popup("##picker");
        if (!popup.Success)
            return;

        var shown = ProfileStyle.FromRgb(color);
        var picked = new Vector3(shown.X, shown.Y, shown.Z);
        ImGui.SetNextItemWidth(220 * ImGuiHelpers.GlobalScale);
        if (ImGui.ColorPicker3("##color", ref picked, ImGuiColorEditFlags.NoSidePreview | ImGuiColorEditFlags.NoLabel))
            profile.Color = ProfileStyle.ToRgb(picked);
        if (ImGui.IsItemDeactivatedAfterEdit())
            store.Save();
    }

    private void DrawStatus(SettingsUi ui, CharacterProfile profile)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.HourglassHalf, L.StatusHeading);
        if (!ui.Shows())
            return;

        ui.Label(L.StatusLabel);
        var states = Enum.GetValues<RoleplayStatus>();
        var clicked = ui.Chips(
            "status",
            [
                .. states.Select(status => new Chip(
                    L.StatusName(status), status == profile.Status,
                    status == RoleplayStatus.None ? null : ProfileStyle.Of(status))),
            ]);
        if (clicked >= 0)
        {
            profile.Status = states[clicked];
            store.Save();
        }

        TextBox(
            ui, "currently", L.CurrentlyLabel, L.CurrentlyHint, profile.Currently, CharacterProfile.StatusTextLimit, 3,
            v => profile.Currently = v);
        TextBox(
            ui, "ooc", L.OutOfCharacterLabel, L.OutOfCharacterHint, profile.OutOfCharacter,
            CharacterProfile.StatusTextLimit, 3, v => profile.OutOfCharacter = v);
    }

    // ---- Angaben und Texte ----

    private static void DrawFields(SettingsUi ui, CharacterProfile profile)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.IdCard, L.FieldsHeading);
        ui.Note(L.FieldsHint);
        foreach (var field in Enum.GetValues<ProfileField>())
        {
            ui.TextField(L.FieldName(field), profile.Field(field), CharacterProfile.FieldLimit, v =>
            {
                if (v.Length > 0)
                    profile.Fields[field] = v;
                else
                    profile.Fields.Remove(field);
            });
        }
    }

    private void DrawDescription(SettingsUi ui, CharacterProfile profile)
    {
        foreach (var section in Enum.GetValues<ProfileSection>())
        {
            using var card = ui.BeginCard(ProfileWindow.IconOf(section), L.SectionName(section));
            if (!ui.Shows())
                continue;

            TextBox(
                ui, section.ToString(), null, L.SectionHint(section), profile.Section(section),
                CharacterProfile.SectionLimit, 7, v =>
                {
                    if (v.Length > 0)
                        profile.Sections[section] = v;
                    else
                        profile.Sections.Remove(section);
                });
        }
    }

    /// <summary>Ein Textfeld über die ganze Breite der Karte; wird es knapp, steht darunter, wie voll es ist.</summary>
    private void TextBox(
        SettingsUi ui, string id, string? label, string hint, string value, int limit, int lines, Action<string> apply)
    {
        if (label is not null)
            ui.Label(label, hint);

        var scale = ImGuiHelpers.GlobalScale;
        var size = new Vector2(ui.Width, lines * ImGui.GetTextLineHeight() + 14 * scale);
        var min = ui.Canvas(size.Y);
        var after = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(min);
        if (Box(id).Draw($"##{id}", ref value, limit, size))
            apply(value);
        if (Box(id).Left)
            store.Save();

        var active = ImGui.IsItemActive();
        if (label is null && value.Length == 0 && !active)
            SettingsUi.Text(min + new Vector2(10, 6) * scale, Theme.Muted, hint, size.X - 20 * scale);

        var focus = ui.Motion.To(ImGui.GetID($"focus{id}"), active);
        ImGui.GetWindowDrawList().AddRect(
            min, min + size, SettingsUi.Color(Theme.Accent, 0.8f * focus), 6 * scale, ImDrawFlags.None, 1.5f * scale);

        ImGui.SetCursorScreenPos(after);
        var used = System.Text.Encoding.UTF8.GetByteCount(value) * 100 / limit;
        if (used < 80)
            return;

        var text = L.FieldFull(Math.Min(used, 100));
        SettingsUi.Text(
            new Vector2(min.X + size.X - ImGui.CalcTextSize(text).X, after.Y - 5 * scale),
            used < 98 ? Theme.Muted : ChatColors.Error, text);
        ImGui.SetCursorScreenPos(after + new Vector2(0, ImGui.GetTextLineHeight()));
    }

    private WrappedTextBox Box(string id)
    {
        if (!boxes.TryGetValue(id, out var box))
            boxes[id] = box = new WrappedTextBox();

        return box;
    }

    // ---- Auf einen Blick ----

    private void DrawGlances(SettingsUi ui, CharacterProfile profile)
    {
        using (ui.BeginCard(FontAwesomeIcon.Eye, L.GlancesHeading))
        {
            ui.Note(L.GlancesHint);
            var removed = -1;
            for (var i = 0; i < profile.Glances.Count; i++)
            {
                using var id = ImRaii.PushId(i);
                if (DrawGlance(ui, profile.Glances[i], i))
                    removed = i;
            }

            if (removed >= 0)
            {
                // Die Felder dahinter gehören jetzt zu anderen Einträgen.
                profile.Glances.RemoveAt(removed);
                boxes.Clear();
                store.Save();
            }

            if (!ui.Shows())
                return;

            ui.PlaceButton();
            if (ui.Button(
                    L.AddGlance(profile.Glances.Count, CharacterProfile.MaxGlances), FontAwesomeIcon.Plus,
                    enabled: profile.Glances.Count < CharacterProfile.MaxGlances))
            {
                profile.Glances.Add(new ProfileGlance());
            }

            ui.AfterButton();
        }
    }

    /// <returns>Wahr, wenn der Eintrag weg soll.</returns>
    private bool DrawGlance(SettingsUi ui, ProfileGlance glance, int number)
    {
        if (!ui.Shows())
            return false;

        var scale = ImGuiHelpers.GlobalScale;
        var tile = 46 * scale;
        var line = ImGui.GetFrameHeight();
        var box = new Vector2(ui.Width - tile - 12 * scale, 2 * ImGui.GetTextLineHeight() + 14 * scale);
        var min = ui.Canvas(line + 6 * scale + box.Y);
        var after = ImGui.GetCursorScreenPos();

        ImGui.SetCursorScreenPos(min);
        if (ImGui.InvisibleButton("##icon", new Vector2(tile)))
            ImGui.OpenPopup("##icons");

        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            Theme.Tooltip(L.ChooseIcon);
        }

        ProfileWindow.DrawTile(
            min, tile, (FontAwesomeIcon)glance.Icon, ui.Motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered()));
        DrawIcons(glance);

        var left = min + new Vector2(tile + 12 * scale, 0);
        ImGui.SetCursorScreenPos(left);
        ImGui.SetNextItemWidth(box.X - line - 6 * scale);
        var title = glance.Title;
        if (ImGui.InputTextWithHint("##title", L.GlanceTitleHint, ref title, CharacterProfile.GlanceTitleLimit))
            glance.Title = title;
        if (ImGui.IsItemDeactivatedAfterEdit())
            store.Save();

        ImGui.SetCursorScreenPos(left + new Vector2(box.X - line, 0));
        var remove = ChatTabStrip.DrawIconButton("##remove", FontAwesomeIcon.Trash, line, false, L.RemoveGlance);

        var place = left + new Vector2(0, line + 6 * scale);
        ImGui.SetCursorScreenPos(place);
        var text = glance.Text;
        var field = Box($"glance{number}");
        if (field.Draw("##text", ref text, CharacterProfile.GlanceTextLimit, box))
            glance.Text = text;
        if (field.Left)
            store.Save();
        if (text.Length == 0 && !ImGui.IsItemActive())
            SettingsUi.Text(place + new Vector2(10, 6) * scale, Theme.Muted, L.GlanceTextHint, box.X - 20 * scale);

        ImGui.SetCursorScreenPos(after);
        return remove;
    }

    private void DrawIcons(ProfileGlance glance)
    {
        const int Columns = 10;
        var scale = ImGuiHelpers.GlobalScale;
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(4, 4) * scale);
        using var popup = ImRaii.Popup("##icons");
        if (!popup.Success)
            return;

        for (var i = 0; i < ProfileIcons.All.Count; i++)
        {
            var icon = ProfileIcons.All[i];
            if (i % Columns != 0)
                ImGui.SameLine();

            if (!ChatTabStrip.DrawIconButton($"##icon{i}", icon, 30 * scale, (int)icon == glance.Icon, null))
                continue;

            glance.Icon = (int)icon;
            store.Save();
            ImGui.CloseCurrentPopup();
        }
    }

    // ---- Wesenszüge ----

    private void DrawTraits(SettingsUi ui, CharacterProfile profile)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.BalanceScale, L.TraitsHeading);
        ui.Note(L.TraitsHint);
        foreach (var trait in Enum.GetValues<ProfileTrait>())
        {
            using var id = ImRaii.PushId((int)trait);
            var height = 28 * ImGuiHelpers.GlobalScale;
            var min = ui.Canvas(height);
            var after = ImGui.GetCursorScreenPos();
            var value = profile.Trait(trait);
            var top = min + new Vector2(0, (height - ImGui.GetTextLineHeight()) / 2);
            var hover = ImGui.GetID("hover");
            var (left, right) = ProfileWindow.DrawTrait(top, ui.Width, trait, value, ui.Motion.Peek(hover));

            // Klicken oder Ziehen setzt den Punkt auf die nächste Stufe.
            const int Steps = 2 * CharacterProfile.TraitReach;
            var step = (right - left) / Steps;
            ImGui.SetCursorScreenPos(new Vector2(left - step / 2, min.Y));
            ImGui.InvisibleButton("##trait", new Vector2(right - left + step, height));
            ui.Motion.To(hover, ImGui.IsItemHovered() || ImGui.IsItemActive());
            if (ImGui.IsItemHovered())
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

            if (ImGui.IsItemActive())
            {
                var chosen = (int)MathF.Round((ImGui.GetIO().MousePos.X - left) / step) - CharacterProfile.TraitReach;
                chosen = Math.Clamp(chosen, -CharacterProfile.TraitReach, CharacterProfile.TraitReach);
                if (chosen == 0)
                    profile.Traits.Remove(trait);
                else
                    profile.Traits[trait] = chosen;
            }

            if (ImGui.IsItemDeactivated())
                store.Save();

            ImGui.SetCursorScreenPos(after);
        }
    }
}
