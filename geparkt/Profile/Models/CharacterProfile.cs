using System.Text.Json.Serialization;

namespace RpCompanion.Models;

/// <summary>Aktueller Rollenspiel-Status eines Charakters.</summary>
public enum RpStatus
{
    OutOfCharacter,
    InCharacter,
    LookingForRp,
    DoNotDisturb,
}

/// <summary>Frei benanntes Zusatzfeld, z. B. "Lieblingsgetränk".</summary>
public sealed class ProfileField
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

/// <summary>Persönlichkeitszug als Regler zwischen zwei Gegensätzen.</summary>
public sealed class PersonalityTrait
{
    public const int Maximum = 10;

    public string Left { get; set; } = string.Empty;
    public string Right { get; set; } = string.Empty;

    /// <summary>0 = ganz links, <see cref="Maximum"/> = ganz rechts.</summary>
    public int Value { get; set; } = Maximum / 2;
}

/// <summary>"Auf den ersten Blick": etwas, das anderen sofort auffällt.</summary>
public sealed class Glance
{
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    [JsonIgnore]
    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Text);
}

/// <summary>
/// Ein RP-Charakterprofil. Reines Datenobjekt ohne Dalamud-Abhängigkeit, damit es
/// unverändert für JSON-Speicherung und späteren Netzwerk-Sync genutzt werden kann.
/// </summary>
public sealed class CharacterProfile
{
    public const int GlanceSlots = 5;

    /// <summary>Version des Datenformats, für spätere Migrationen.</summary>
    public int SchemaVersion { get; set; } = 1;

    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Interner Name zur Unterscheidung mehrerer eigener Profile.</summary>
    public string ProfileName { get; set; } = "Neues Profil";

    // Merkmale
    public string Title { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullTitle { get; set; } = string.Empty;
    public string Race { get; set; } = string.Empty;
    public string Occupation { get; set; } = string.Empty;

    // Bewusst Freitext: "um die 300" oder "unbekannt" sind im RP gültige Angaben.
    public string Age { get; set; } = string.Empty;
    public string Height { get; set; } = string.Empty;
    public string BodyShape { get; set; } = string.Empty;
    public string EyeColor { get; set; } = string.Empty;
    public string Birthplace { get; set; } = string.Empty;
    public string Residence { get; set; } = string.Empty;
    public string Relationship { get; set; } = string.Empty;

    public List<ProfileField> AdditionalFields { get; set; } = [];
    public List<PersonalityTrait> Traits { get; set; } = [];
    public List<Glance> Glances { get; set; } = [];

    // Über den Charakter
    public string Appearance { get; set; } = string.Empty;
    public string Biography { get; set; } = string.Empty;

    // Aktuell und OOC
    public RpStatus Status { get; set; } = RpStatus.OutOfCharacter;
    public string Currently { get; set; } = string.Empty;
    public string OocCurrently { get; set; } = string.Empty;
    public string OocInfo { get; set; } = string.Empty;

    /// <summary>Letzte inhaltliche Änderung (UTC); Grundlage für den Sync-Abgleich.</summary>
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>"Titel Vorname Nachname", leere Teile werden ausgelassen.</summary>
    [JsonIgnore]
    public string DisplayName => string.Join(
        ' ',
        new[] { Title, FirstName, LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => part.Trim()));

    /// <summary>Füllt die Plätze für den ersten Blick auf die feste Anzahl auf.</summary>
    public void EnsureGlanceSlots()
    {
        while (Glances.Count < GlanceSlots)
            Glances.Add(new Glance());
    }
}
