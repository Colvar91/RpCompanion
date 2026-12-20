using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RpCompanion.Models;

/// <summary>Die gespeicherten Einstellungen eines Charakters.</summary>
public sealed class CharacterSettings
{
    /// <summary>Nummer des Charakters; bleibt auch nach Umbenennen oder Weltenwechsel gleich.</summary>
    public ulong ContentId { get; set; }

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

    /// <summary>In der Konfiguration stehen jetzt die Einstellungen eines anderen Charakters.</summary>
    public event Action? Switched;

    /// <summary>
    /// Beim Einloggen. Wer zum ersten Mal kommt, übernimmt die zuletzt benutzten
    /// Einstellungen und hat ab dann seine eigenen.
    /// </summary>
    public void LogIn(ulong contentId)
    {
        if (contentId == 0 || contentId == configuration.ActiveCharacter)
            return;

        Store();
        configuration.ActiveCharacter = contentId;
        if (Find(contentId) is { } known)
            Restore(configuration, known.Settings);

        Switched?.Invoke();
    }

    /// <summary>Merkt sich die aktuellen Einstellungen für den Charakter; vor jedem Speichern aufrufen.</summary>
    public void Store()
    {
        // Vor dem allerersten Einloggen gehören sie noch niemandem.
        if (configuration.ActiveCharacter == 0)
            return;

        var entry = Find(configuration.ActiveCharacter);
        if (entry is null)
            configuration.Characters.Add(entry = new CharacterSettings { ContentId = configuration.ActiveCharacter });

        entry.Settings = Snapshot(configuration);
    }

    /// <summary>Wie viele andere Charaktere eigene Einstellungen haben.</summary>
    public int OtherCount => configuration.Characters.Count(entry => entry.ContentId != configuration.ActiveCharacter);

    /// <summary>
    /// Überschreibt die Einstellungen aller anderen mit den jetzigen. Die Namen, auf die der
    /// Chat achtet, behält jeder: Das sind meist Spitznamen des Charakters.
    /// </summary>
    public void CopyToOthers()
    {
        Store();
        if (Find(configuration.ActiveCharacter) is not { } own)
            return;

        const string Words = nameof(Configuration.MentionWords);
        foreach (var other in configuration.Characters.Where(entry => entry != own))
        {
            var words = other.Settings[Words]?.DeepClone() ?? string.Empty;
            other.Settings = (JObject)own.Settings.DeepClone();
            other.Settings[Words] = words;
        }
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
