namespace RpCompanion.Models;

/// <summary>Womit das Spiel eine Person eindeutig benennt. 0, wo es nichts mitgeteilt hat.</summary>
public readonly record struct PersonId(ulong ContentId, ulong AccountId);

/// <summary>
/// Ordnet Kennungen den Personen zu, die im Chat geschrieben haben. Das Spiel meldet die
/// Kennung getrennt von der Nachricht, aber immer direkt nach ihr.
/// <para>
/// Alles bleibt im Arbeitsspeicher, auch während eines Updates, und wird beim Ausloggen vergessen:
/// Fremde Kennungen gehören in keine Datei und in kein Protokoll.
/// </para>
/// </summary>
public sealed class PersonDirectory
{
    private readonly Dictionary<(string Name, uint WorldId), Person> known = [];

    // Wessen Nachricht gerade ankam; auf sie folgt die Kennung.
    private (string Name, string? World, uint WorldId)? writer;

    /// <summary>Eine Nachricht dieser Person kam an. Die nächste Kennung gehört zu ihr.</summary>
    public void Wrote(string name, string? world, uint worldId) => writer = (name, world, worldId);

    /// <summary>Eine Nachricht kam an, die niemandem gehört. Was jetzt noch gemeldet wird, zählt nicht.</summary>
    public void WroteNobody() => writer = null;

    /// <param name="ownContentId">
    /// Die eigene Kennung. Beim eigenen Geflüsterten steht als Absender der Empfänger da; ihm
    /// darf sie nicht zugeordnet werden.
    /// </param>
    public void Identify(PersonId id, ulong ownContentId)
    {
        if (writer is not { } person)
            return;

        // Je Nachricht eine Kennung.
        writer = null;
        if (id.ContentId == 0 || ownContentId == 0 || id.ContentId == ownContentId)
            return;

        known[(person.Name, person.WorldId)] = new Person(person.World, id);
    }

    /// <summary>
    /// Die Kennung einer Person; null, wenn sie noch nichts geschrieben hat oder ohne ihre Welt
    /// mehrere gemeint sein könnten.
    /// </summary>
    /// <param name="worldId">Heimatwelt; 0, wenn sie unbekannt ist.</param>
    public PersonId? Find(string name, string? world, uint worldId)
    {
        if (worldId != 0)
            return known.TryGetValue((name, worldId), out var person) ? person.Id : null;

        PersonId? found = null;
        foreach (var (key, person) in known)
        {
            if (key.Name != name || (!string.IsNullOrEmpty(world) && person.World != world))
                continue;

            if (found is not null)
                return null;

            found = person.Id;
        }

        return found;
    }

    public IReadOnlyList<KnownPerson> Keep() =>
    [
        .. known.Select(entry => new KnownPerson(
            entry.Key.Name, entry.Value.World, entry.Key.WorldId, entry.Value.Id.ContentId, entry.Value.Id.AccountId)),
    ];

    /// <summary>Nach einem Update; was das Spiel inzwischen gemeldet hat, ist neuer und gilt.</summary>
    public void Restore(IReadOnlyList<KnownPerson> persons)
    {
        foreach (var person in persons)
        {
            known.TryAdd(
                (person.Name, person.WorldId), new Person(person.World, new PersonId(person.ContentId, person.AccountId)));
        }
    }

    public void Clear()
    {
        known.Clear();
        writer = null;
    }

    private readonly record struct Person(string? World, PersonId Id);
}
