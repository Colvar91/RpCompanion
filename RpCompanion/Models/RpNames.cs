using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>Der Name einer Figur und seine Farbe (0xRRGGBB), falls sie eine hat.</summary>
public readonly record struct RpName(string Name, int? Color);

/// <summary>
/// Zeigt im Chat statt des Charakternamens den Namen aus dem Profil. Nur die Anzeige ändert
/// sich; Klicks und Textdateien bleiben beim echten Namen.
/// </summary>
/// <param name="own">Das eigene Profil, das gerade gilt.</param>
public sealed class RpNames(Func<ProfileBook> book, Func<CharacterProfile?> own, Func<bool> enabled)
{
    /// <summary>Ändert sich, sobald Namen anders aussehen können; 0 bei Charakternamen.</summary>
    public int Shape => enabled() ? book().Version : 0;

    /// <summary>Der Name der Figur, die vorn in der Zeile steht; null, wenn es beim Charakternamen bleibt.</summary>
    public RpName? Of(ChatEntry entry)
    {
        // Bei den Emotes des Spiels gehört der Name zum Satz.
        if (!enabled() || entry.Type == XivChatType.StandardEmote || ChatLinks.SenderOf(entry) is not { } sender)
            return null;

        // Beim eigenen Geflüsterten steht vorn, an wen es ging.
        var profile = entry.IsOwn && entry.Type != XivChatType.TellOutgoing
            ? own()
            : book().Find(sender.Name, sender.World)?.Profile;

        return profile is not null && !string.IsNullOrWhiteSpace(profile.Name)
            ? new RpName(profile.Name.Trim(), profile.Color)
            : null;
    }
}
