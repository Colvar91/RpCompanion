using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RpCompanion.Models;

/// <summary>Die gespeicherten Einstellungen eines Charakters.</summary>
public sealed class CharacterSettings
{
    /// <summary>Nummer des Charakters; bleibt auch nach Umbenennen oder Weltenwechsel gleich.</summary>
    public ulong ContentId { get; set; }

    /// <summary>Leer, bis man sich ab Version 0.5.25.0 einmal mit ihm eingeloggt hat.</summary>
    public string Name { get; set; } = string.Empty;

    public string World { get; set; } = string.Empty;

    public JObject Settings { get; set; } = [];
}

/// <summary>Eine Einstellung, die für alle Charaktere gemeinsam gilt.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SharedByCharactersAttribute : Attribute;

/// <summary>
/// Gibt jedem Charakter von selbst seine eigenen Einstellungen. Alle Fenster lesen weiter aus
/// derselben <see cref="Configuration"/>; beim Einloggen wird ihr Inhalt ausgetauscht.
/// </summary>
public sealed class CharacterSettingsStore(Configuration configuration)
{
    // Neue Einstellungen gehören von selbst dazu, außer sie sind als gemeinsam markiert.
    private static readonly PropertyInfo[] OwnSettings =
    [
        .. typeof(Configuration).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property =>
            property is { CanRead: true, CanWrite: true }
            && property.GetCustomAttribute<SharedByCharactersAttribute>() is null),
    ];

    // Unabhängig davon, wie Dalamud gerade speichert.
    private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings());

    private ulong? takeOverFrom;

    /// <summary>In der Konfiguration stehen jetzt die Einstellungen eines anderen Charakters.</summary>
    public event Action? Switched;

    /// <summary>Der angemeldete Charakter hat einen neuen Namen oder überhaupt erst einen.</summary>
    public event Action? Named;

    /// <summary>Alle anderen Charaktere mit eigenen Einstellungen, nach Namen sortiert.</summary>
    public IReadOnlyList<CharacterSettings> Others =>
    [
        .. configuration.Characters
            .Where(entry => entry.ContentId != configuration.ActiveCharacter)
            .OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(entry => entry.World, StringComparer.CurrentCultureIgnoreCase),
    ];

    /// <summary>
    /// Beim Einloggen. Wer zum ersten Mal kommt, übernimmt die zuletzt benutzten
    /// Einstellungen und hat ab dann seine eigenen.
    /// </summary>
    public void LogIn(ulong contentId, string name, string world)
    {
        if (contentId == 0)
            return;

        var switched = contentId != configuration.ActiveCharacter;
        if (switched)
        {
            Store();
            configuration.ActiveCharacter = contentId;
            if (Find(contentId) is { } known)
                Restore(configuration, known.Settings);
        }

        // Auch wer angemeldet bleibt, kann nach einem Update noch ohne Namen sein.
        var own = Own();
        var named = name.Length > 0 && (own.Name, own.World) != (name, world);
        if (named)
            (own.Name, own.World) = (name, world);

        if (switched)
            Switched?.Invoke();
        else if (named)
            Named?.Invoke();
    }

    /// <summary>Merkt sich die aktuellen Einstellungen für den Charakter; vor jedem Speichern aufrufen.</summary>
    public void Store()
    {
        // Vor dem allerersten Einloggen gehören sie noch niemandem.
        if (configuration.ActiveCharacter != 0)
            Own().Settings = Snapshot(configuration);
    }

    /// <summary>
    /// Ersetzt die jetzigen Einstellungen durch die eines anderen Charakters, aber erst mit
    /// <see cref="ApplyTakeOver"/>.
    /// </summary>
    public void TakeOver(CharacterSettings other) => takeOverFrom = other.ContentId;

    /// <summary>Vor dem Zeichnen aufrufen, damit kein Fenster mittendrin andere Einstellungen bekommt.</summary>
    public void ApplyTakeOver()
    {
        if (takeOverFrom is not { } from)
            return;

        takeOverFrom = null;
        if (from == configuration.ActiveCharacter || Find(from) is not { } other)
            return;

        // Die Namen, auf die der Chat achtet, sind meist Spitznamen des Charakters. Und kein
        // Fenster soll dabei auf- oder zugehen.
        var (words, snooper) = (configuration.MentionWords, configuration.SnooperOpen);
        Restore(configuration, other.Settings);
        (configuration.MentionWords, configuration.SnooperOpen) = (words, snooper);
        Switched?.Invoke();
    }

    private CharacterSettings Own()
    {
        if (Find(configuration.ActiveCharacter) is { } own)
            return own;

        own = new CharacterSettings { ContentId = configuration.ActiveCharacter, Settings = Snapshot(configuration) };
        configuration.Characters.Add(own);
        return own;
    }

    private CharacterSettings? Find(ulong contentId) =>
        configuration.Characters.Find(entry => entry.ContentId == contentId);

    private static JObject Snapshot(Configuration configuration)
    {
        var settings = new JObject();
        foreach (var property in OwnSettings)
        {
            settings[property.Name] = property.GetValue(configuration) is { } value
                ? JToken.FromObject(value, Serializer)
                : JValue.CreateNull();
        }

        return settings;
    }

    private static void Restore(Configuration configuration, JObject settings)
    {
        // Was fehlt (neuere Einstellungen) oder unlesbar ist, bekommt die Vorgabe und nicht den
        // Wert des vorigen Charakters.
        var defaults = new Configuration();
        foreach (var property in OwnSettings)
            property.SetValue(configuration, Read(property, settings) ?? property.GetValue(defaults));
    }

    private static object? Read(PropertyInfo property, JObject settings)
    {
        try
        {
            return settings[property.Name]?.ToObject(property.PropertyType, Serializer);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or FormatException or OverflowException)
        {
            return null;
        }
    }
}
