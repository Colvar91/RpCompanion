using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Zeigt am Mauszeiger das Wichtigste aus dem Profil, sobald er in der Spielwelt auf jemandem
/// steht, den man kennt.
/// </summary>
/// <param name="pointedAt">Der Spieler unter dem Mauszeiger, sonst null.</param>
public sealed class ProfileTip(
    Configuration configuration,
    ProfileStore store,
    ChatFonts fonts,
    Func<LoggedInCharacter?> character,
    Func<(string Name, string? World)?> pointedAt,
    Func<bool> canDraw)
{
    // Längeres steht im Profil.
    private const int MaxText = 260;

    /// <summary>Im Zeichnen-Ereignis aufrufen, außerhalb aller Fenster.</summary>
    public void Draw()
    {
        // Mit verborgenen Namen verriete das Profil, wer es ist.
        if (!configuration.ShowProfileTip || configuration.HideNames || !canDraw()
            || ImGui.GetIO().WantCaptureMouse || pointedAt() is not { } person)
        {
            return;
        }

        var isOwn = character() is { } me && me.Is(person.Name, person.World);
        var entry = isOwn ? null : store.Book.Find(person.Name, person.World);
        var profile = isOwn ? store.Book.ActiveOf(character()!.ContentId)?.Profile : entry?.Profile;
        if (profile is not { IsEmpty: false } && entry is not { IsEmpty: false })
            return;

        Theme.Push(configuration.ChatLook());
        try
        {
            using var font = fonts.Push(0);
            DrawTip(profile ?? new CharacterProfile(), person.Name, entry);
        }
        finally
        {
            Theme.Pop();
        }
    }

    private static void DrawTip(CharacterProfile profile, string characterName, KnownPerson? entry)
    {
        using var spacing = Theme.PushMenuSpacing();
        using var tooltip = ImRaii.Tooltip();
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 24);

        Text(profile.NameOr(characterName), ProfileStyle.NameColor(profile.Color));
        if (profile.Title.Length > 0)
            Text(profile.Title, Theme.Idle);

        var summary = string.Join(
            "  ·  ",
            new[] { ProfileField.Race, ProfileField.Occupation, ProfileField.Age }
                .Select(profile.Field).Where(text => text.Length > 0));
        if (summary.Length > 0)
            Text(summary, Theme.Muted);
        if (profile.Status != RoleplayStatus.None)
            Text(L.StatusName(profile.Status), ProfileStyle.Of(profile.Status));

        if (profile.Currently.Length > 0)
        {
            ImGui.Separator();
            Text(Shorten(profile.Currently));
        }

        var glances = profile.Glances.Where(glance => !glance.IsEmpty).ToList();
        if (glances.Count > 0)
        {
            ImGui.Separator();
            foreach (var glance in glances)
                DrawGlance(glance);
        }

        if (entry is not null && (entry.Relation != Relation.None || !string.IsNullOrWhiteSpace(entry.Notes)))
        {
            ImGui.Separator();
            if (entry.Relation != Relation.None)
                Text(L.RelationName(entry.Relation), ProfileStyle.Of(entry.Relation));
            if (!string.IsNullOrWhiteSpace(entry.Notes))
                Text(Shorten(entry.Notes), Theme.Muted);
        }

        ImGui.PopTextWrapPos();
    }

    private static void DrawGlance(ProfileGlance glance)
    {
        var start = ImGui.GetCursorPosX();
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Theme.Gold, ((FontAwesomeIcon)glance.Icon).ToIconString());

        ImGui.SameLine(start + 26 * ImGuiHelpers.GlobalScale);
        Text(glance.Title.Length > 0 ? glance.Title : Shorten(glance.Text));
    }

    /// <summary>Der Anfang eines langen Textes ohne Absätze, möglichst bis zu einem ganzen Wort.</summary>
    public static string Shorten(string text)
    {
        text = text.Trim().Replace('\n', ' ');
        if (text.Length <= MaxText)
            return text;

        var end = text.LastIndexOf(' ', MaxText);
        if (end < MaxText / 2)
            end = char.IsLowSurrogate(text[MaxText]) ? MaxText - 1 : MaxText;

        return text[..end].TrimEnd() + " …";
    }

    private static void Text(string text, Vector4? color = null)
    {
        // Spielereingaben nie als Format-String lesen.
        using var pushed = ImRaii.PushColor(ImGuiCol.Text, color ?? Vector4.One, color is not null);
        ImGui.TextUnformatted(text);
    }
}
