using System.Globalization;
using Newtonsoft.Json.Linq;

namespace RpCompanion.Models;

/// <summary>Wie die eigene Figur zu jemandem steht; wird mit dem Namen gespeichert.</summary>
public enum Relation
{
    None,
    Friend,
    Family,
    Love,
    Business,
    Neutral,
    Enemy,
}

/// <summary>Eines der eigenen Profile. Es gehört genau einem Charakter.</summary>
public sealed record OwnProfile(Guid Id, ulong Character, CharacterProfile Profile);

/// <summary>Jemand, dessen Profil man hat oder zu dem man sich etwas notiert hat.</summary>
public sealed class KnownPerson(string name, string world)
{
    public const int NameLimit = 64;
    public const int NotesLimit = 5000;

    public string Name { get; } = name;

    public string World { get; } = world;

    /// <summary>Nur für einen selbst, wird nie weitergegeben.</summary>
    public Relation Relation { get; set; }

    /// <inheritdoc cref="Relation"/>
    public string Notes { get; set; } = string.Empty;

    public CharacterProfile? Profile { get; set; }

    /// <summary>Von wann das Profil ist.</summary>
    public DateOnly? ProfileDate { get; set; }

    /// <summary>Weder Profil noch Notizen: Der Eintrag wird nicht gebraucht.</summary>
    public bool IsEmpty => Profile is null && Relation == Relation.None && string.IsNullOrWhiteSpace(Notes);

    public static DateOnly? ReadDate(JObject json, string key) =>
        DateOnly.TryParseExact(
            ProfileJson.Text(json, key, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
}

/// <summary>Die eigenen Profile und das Verzeichnis aller, die man kennt.</summary>
public sealed class ProfileBook
{
    private readonly List<OwnProfile> own = [];
    private readonly Dictionary<ulong, Guid> active = [];
    private readonly Dictionary<(string Name, string World), KnownPerson> people = [];

    /// <summary>Alle im Verzeichnis, nach dem Namen der Figur sortiert.</summary>
    public IReadOnlyList<KnownPerson> People =>
    [
        .. people.Values
            .OrderBy(person => person.Profile?.NameOr(person.Name) ?? person.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(person => person.World, StringComparer.CurrentCultureIgnoreCase),
    ];

    /// <summary>Steigt mit jeder Änderung; wer etwas daraus ableitet, erkennt daran, ob es noch stimmt.</summary>
    public int Version { get; private set; } = 1;

    /// <summary>Nach dem Ändern eines Profils oder Eintrags aufrufen.</summary>
    public void Changed() => Version++;

    // ---- Eigene ----

    public IReadOnlyList<OwnProfile> OwnOf(ulong character) => own.FindAll(profile => profile.Character == character);

    /// <summary>Das Profil, das der Charakter gerade benutzt; null, solange er keines hat.</summary>
    public OwnProfile? ActiveOf(ulong character) =>
        active.TryGetValue(character, out var id) && own.Find(profile => profile.Id == id) is { } chosen
            ? chosen
            : own.Find(profile => profile.Character == character);

    /// <summary>Legt ein Profil an und benutzt es gleich.</summary>
    public OwnProfile Add(ulong character, CharacterProfile profile)
    {
        var added = new OwnProfile(Guid.NewGuid(), character, profile);
        own.Add(added);
        Activate(added);
        return added;
    }

    public void Activate(OwnProfile profile)
    {
        active[profile.Character] = profile.Id;
        Changed();
    }

    public void Remove(OwnProfile profile)
    {
        own.Remove(profile);
        if (active.GetValueOrDefault(profile.Character) == profile.Id)
            active.Remove(profile.Character);

        Changed();
    }

    // ---- Andere ----

    /// <param name="world">Heimatwelt; ohne sie zählt der Name allein, wenn ihn nur eine Person trägt.</param>
    public KnownPerson? Find(string name, string? world)
    {
        if (!string.IsNullOrEmpty(world))
            return people.GetValueOrDefault((name, world));

        var same = people.Values.Where(person => person.Name == name).Take(2).ToList();
        return same.Count == 1 ? same[0] : null;
    }

    /// <summary>Der Eintrag zu dieser Person, bei Bedarf neu.</summary>
    public KnownPerson Meet(string name, string world)
    {
        if (people.TryGetValue((name, world), out var known))
            return known;

        Changed();
        return people[(name, world)] = new KnownPerson(name, world);
    }

    /// <summary>Übernimmt ein Profil; eigene Notizen zu der Person bleiben.</summary>
    public KnownPerson Take(SharedProfile shared)
    {
        var person = Meet(shared.Name, shared.World);
        person.Profile = shared.Profile;
        person.ProfileDate = shared.Date;
        Changed();
        return person;
    }

    public void Forget(KnownPerson person)
    {
        people.Remove((person.Name, person.World));
        Changed();
    }

    // ---- Datei ----

    public JObject Write()
    {
        var file = new JObject { ["version"] = 1 };
        file["own"] = new JArray(own.Select(entry => new JObject
        {
            ["id"] = entry.Id.ToString(),
            ["character"] = entry.Character.ToString(CultureInfo.InvariantCulture),
            ["active"] = ActiveOf(entry.Character) == entry,
            ["profile"] = ProfileJson.Write(entry.Profile),
        }));

        var entries = new JArray();
        foreach (var person in people.Values.Where(person => !person.IsEmpty))
        {
            var entry = new JObject { ["name"] = person.Name, ["world"] = person.World };
            if (person.Relation != Relation.None)
                entry["relation"] = person.Relation.ToString();

            ProfileJson.Put(entry, "notes", person.Notes);
            if (person.Profile is not null)
                entry["profile"] = ProfileJson.Write(person.Profile);
            if (person.ProfileDate is { } date)
                entry["date"] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            entries.Add(entry);
        }

        file["people"] = entries;
        return file;
    }

    public static ProfileBook Read(JObject file)
    {
        var book = new ProfileBook();
        foreach (var entry in (file["own"] as JArray ?? []).OfType<JObject>())
        {
            // Als Text gespeichert: Die Nummer ist größer, als manche JSON-Leser genau können.
            if (!ulong.TryParse(ProfileJson.Text(entry, "character", 20), CultureInfo.InvariantCulture, out var character)
                || entry["profile"] is not JObject profile)
            {
                continue;
            }

            var id = Guid.TryParse(ProfileJson.Text(entry, "id", 40), out var known) ? known : Guid.NewGuid();
            book.own.Add(new OwnProfile(id, character, ProfileJson.Read(profile)));
            if (entry["active"] is JValue { Value: true })
                book.active[character] = id;
        }

        foreach (var entry in (file["people"] as JArray ?? []).OfType<JObject>())
        {
            var name = ProfileJson.Text(entry, "name", KnownPerson.NameLimit);
            if (name.Length == 0)
                continue;

            var person = new KnownPerson(name, ProfileJson.Text(entry, "world", KnownPerson.NameLimit))
            {
                Relation = ProfileJson.Named<Relation>(ProfileJson.Text(entry, "relation", 40)) ?? Relation.None,
                Notes = ProfileJson.Text(entry, "notes", KnownPerson.NotesLimit, multiline: true),
                Profile = entry["profile"] is JObject profile ? ProfileJson.Read(profile) : null,
                ProfileDate = KnownPerson.ReadDate(entry, "date"),
            };
            book.people[(person.Name, person.World)] = person;
        }

        return book;
    }
}
