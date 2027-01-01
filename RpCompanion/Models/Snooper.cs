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

    /// <summary>Nach einem Update: wieder dieselbe Person verfolgen.</summary>
    public void Restore(KeptPerson? person, bool pinned)
    {
        if (person is null)
            return;

        Person = (person.Name, person.World);
        Pinned = pinned;
    }

    public void Clear()
    {
        Person = null;
        Pinned = false;
    }

    /// <summary>Was die Person in den öffentlichen Kanälen sagt und tut.</summary>
    public bool Shows(ChatEntry entry) =>
        Person is { } person
        && !entry.IsDivider
        && ChatRange.AppliesTo(entry.Type)
        && ChatRange.Speaker(entry) is { } speaker
        && speaker.Name == person.Name
        && (person.World is null || speaker.World is null || speaker.World == person.World);
}
