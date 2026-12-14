namespace RpCompanion.Models;

/// <summary>
/// Verfolgt eine Person und zeigt nur, was sie sagt und tut. Folgt dem Ziel, bis sie
/// festgehalten wird; ohne Spieler im Ziel bleibt die zuletzt verfolgte Person.
/// Gilt nur für die laufende Sitzung.
/// </summary>
public sealed class Snooper
{
    /// <summary>Die verfolgte Person, null solange noch niemand anvisiert war.</summary>
    public (string Name, string? World)? Person { get; private set; }

    /// <summary>Festgehalten: Ein anderes Ziel ändert nichts mehr.</summary>
    public bool Pinned { get; private set; }

    /// <summary>Mit dem aktuellen Ziel aufrufen; leer, wenn kein Spieler anvisiert ist.</summary>
    public void Follow(string? name, string? world)
    {
        if (Pinned || string.IsNullOrEmpty(name))
            return;

        Person = (name, string.IsNullOrEmpty(world) ? null : world);
    }

    /// <summary>Festhalten geht nur, wenn jemand verfolgt wird.</summary>
    public void TogglePin() => Pinned = !Pinned && Person is not null;

    public void Clear()
    {
        Person = null;
        Pinned = false;
    }

    /// <summary>Was die Person in den öffentlichen Kanälen sagt und tut.</summary>
    public bool Shows(ChatEntry entry) =>
        Person is { } person
        && !entry.IsDivider
        && ChatChannels.KindOf(entry.Type) is ChatChannelKind.Say or ChatChannelKind.Yell or ChatChannelKind.Shout
            or ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote
        && entry.SenderName == person.Name
        && (person.World is null || entry.SenderWorld is null || entry.SenderWorld == person.World);
}
