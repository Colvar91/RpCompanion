using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Die Chat-Reichweite: In Sagen, Rufen, Schreien und Emotes erscheint auf Wunsch nur, was
/// Personen im Umkreis schreiben. Die Entfernung wird beim Empfang gemessen und mit der
/// Nachricht aufbewahrt, so wirkt ein anderer Wert sofort auch auf das schon Gezeigte.
/// </summary>
public static class ChatRange
{
    /// <summary>Kleinste und größte Einstellung in Yalm.</summary>
    public const int Smallest = 2;

    public const int Largest = 50;

    /// <summary>Etwa ein Raum.</summary>
    public const int Default = 10;

    /// <summary>Die Kanäle, die man nur in der Nähe hört.</summary>
    public static bool AppliesTo(XivChatType type) =>
        ChatChannels.KindOf(type) is ChatChannelKind.Say or ChatChannelKind.Yell or ChatChannelKind.Shout
            or ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote;

    public static int Clamp(int yalms) => Math.Clamp(yalms, Smallest, Largest);

    /// <summary>
    /// Wer gesprochen hat. Bei Emotes des Spiels steht der Name mancher Versionen nur im Text,
    /// dann als Link ganz vorne; "Du winkst Aria zu" nennt dagegen nur die Angesprochene.
    /// </summary>
    public static (string Name, string? World, uint WorldId)? Speaker(ChatEntry entry)
    {
        if (entry.SenderName.Length > 0)
            return (entry.SenderName, entry.SenderWorld, entry.SenderWorldId);

        return entry.Type == XivChatType.StandardEmote
            && entry.Links.OfType<PlayerLink>().FirstOrDefault() is { Start: 0 } first
                ? (first.Name, first.World, first.WorldId)
                : null;
    }

    /// <summary>
    /// Zu weit weg für die eingestellte Reichweite. Eigenes und alles, worin der eigene Name
    /// fällt, bleibt sichtbar, ebenso was sich nicht messen ließ.
    /// </summary>
    public static bool IsBeyond(ChatEntry entry, int yalms) =>
        entry.Distance is { } distance && distance > Clamp(yalms)
        && !entry.IsOwn && !entry.IsMention && !entry.IsDivider;

    /// <summary>
    /// Die Entfernung eines Blocks aus mehreren Teilen: die kleinste. So verschwindet nichts,
    /// was schon zu sehen war, nur weil die Person beim nächsten Teil ein Stück weiterging.
    /// </summary>
    public static float? Closer(float? first, float? second) =>
        first is { } a && second is { } b ? Math.Min(a, b) : null;
}
