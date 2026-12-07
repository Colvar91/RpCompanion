using System.Text.Json;
using System.Text.Json.Serialization;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Eigene Profile, ihre Zuordnung zu Charakteren und Notizen zu anderen Spielern,
/// gespeichert in einer JSON-Datei. Wird nur vom Zeichen-Thread benutzt.
/// </summary>
public sealed class ProfileStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    // So lange nach der letzten Änderung warten, damit nicht jeder Tastendruck schreibt.
    private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds(2);

    private readonly string path;
    private readonly Action<Exception, string> logError;
    private readonly Data data;
    private DateTime? dirtySince;

    public ProfileStore(string directory, Action<Exception, string> logError)
    {
        this.logError = logError;
        path = Path.Combine(directory, "profiles.json");
        data = Load();
    }

    public IReadOnlyList<CharacterProfile> Profiles => data.Profiles;

    public CharacterProfile Create()
    {
        var profile = new CharacterProfile();
        data.Profiles.Add(profile);
        MarkDirty();
        return profile;
    }

    public CharacterProfile Duplicate(CharacterProfile source)
    {
        var copy = JsonSerializer.Deserialize<CharacterProfile>(
            JsonSerializer.Serialize(source, JsonOptions), JsonOptions)!;
        copy.Id = Guid.NewGuid();
        copy.ProfileName = $"{source.ProfileName} (Kopie)";
        data.Profiles.Add(copy);
        MarkDirty();
        return copy;
    }

    public void Delete(CharacterProfile profile)
    {
        data.Profiles.Remove(profile);
        foreach (var key in data.ActiveProfiles.Where(pair => pair.Value == profile.Id).Select(pair => pair.Key).ToList())
            data.ActiveProfiles.Remove(key);

        MarkDirty();
    }

    /// <summary>Das Profil, das dieser Charakter gerade verwendet.</summary>
    public CharacterProfile? ActiveFor(CharacterId? character) =>
        character is not null && data.ActiveProfiles.TryGetValue(character.Key, out var id)
            ? data.Profiles.FirstOrDefault(profile => profile.Id == id)
            : null;

    public void SetActive(CharacterId character, CharacterProfile? profile)
    {
        if (profile is null)
            data.ActiveProfiles.Remove(character.Key);
        else
            data.ActiveProfiles[character.Key] = profile.Id;

        MarkDirty();
    }

    public string NoteFor(CharacterId character) => data.Notes.GetValueOrDefault(character.Key, string.Empty);

    public void SetNote(CharacterId character, string note)
    {
        if (string.IsNullOrWhiteSpace(note))
            data.Notes.Remove(character.Key);
        else
            data.Notes[character.Key] = note;

        MarkDirty();
    }

    /// <summary>Nach jeder inhaltlichen Änderung an einem Profil aufrufen.</summary>
    public void Touch(CharacterProfile profile)
    {
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        MarkDirty();
    }

    public void FlushIfDue()
    {
        if (dirtySince is { } since && DateTime.UtcNow - since >= SaveDelay)
            Flush();
    }

    public void Flush()
    {
        if (dirtySince is null)
            return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            // Erst vollständig daneben schreiben: Ein Absturz lässt die alte Datei heil.
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(data, JsonOptions));
            File.Move(temporary, path, overwrite: true);
            dirtySince = null;
        }
        catch (Exception ex)
        {
            logError(ex, "Profile konnten nicht gespeichert werden.");
            dirtySince = DateTime.UtcNow; // Später erneut versuchen.
        }
    }

    public void Dispose() => Flush();

    private void MarkDirty() => dirtySince = DateTime.UtcNow;

    private Data Load()
    {
        if (!File.Exists(path))
            return new Data();

        try
        {
            return JsonSerializer.Deserialize<Data>(File.ReadAllText(path), JsonOptions) ?? new Data();
        }
        catch (JsonException ex)
        {
            // Beschädigte Datei aufheben, statt sie beim nächsten Speichern zu überschreiben.
            var backup = $"{path}.defekt-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(path, backup, overwrite: true);
            logError(ex, $"Profildatei ist beschädigt, Sicherung unter {backup}.");
            return new Data();
        }
    }

    private sealed class Data
    {
        public List<CharacterProfile> Profiles { get; set; } = [];
        public Dictionary<string, Guid> ActiveProfiles { get; set; } = [];
        public Dictionary<string, string> Notes { get; set; } = [];
    }
}
