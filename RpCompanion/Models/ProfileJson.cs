using Newtonsoft.Json.Linq;

namespace RpCompanion.Models;

/// <summary>
/// Ein Profil als JSON, in der Datei wie im Code zum Weitergeben. Gelesen wird nachsichtig:
/// Unbekanntes aus einer neueren Version fällt weg, Unerlaubtes wird gekürzt oder ersetzt.
/// </summary>
public static class ProfileJson
{
    public static JObject Write(CharacterProfile profile)
    {
        var json = new JObject();
        Put(json, "name", profile.Name);
        Put(json, "title", profile.Title);
        Put(json, "currently", profile.Currently);
        Put(json, "ooc", profile.OutOfCharacter);
        if (profile.Color is { } color)
            json["color"] = color;
        if (profile.Status != RoleplayStatus.None)
            json["status"] = profile.Status.ToString();

        PutAll(json, "fields", profile.Fields);
        PutAll(json, "sections", profile.Sections);

        var traits = new JObject();
        foreach (var (trait, value) in profile.Traits.Where(pair => pair.Value != 0).OrderBy(pair => pair.Key))
            traits[trait.ToString()] = value;
        if (traits.Count > 0)
            json["traits"] = traits;

        var glances = new JArray();
        foreach (var glance in profile.Glances.Where(glance => !glance.IsEmpty))
        {
            var entry = new JObject { ["icon"] = glance.Icon };
            Put(entry, "title", glance.Title);
            Put(entry, "text", glance.Text);
            glances.Add(entry);
        }

        if (glances.Count > 0)
            json["glances"] = glances;

        return json;
    }

    public static CharacterProfile Read(JObject json)
    {
        var profile = new CharacterProfile
        {
            Name = Text(json, "name", CharacterProfile.NameLimit),
            Title = Text(json, "title", CharacterProfile.TitleLimit),
            Currently = Text(json, "currently", CharacterProfile.StatusTextLimit, multiline: true),
            OutOfCharacter = Text(json, "ooc", CharacterProfile.StatusTextLimit, multiline: true),
            Color = Number(json["color"]) is >= 0 and <= 0xFFFFFF and var color ? color : null,
            Status = Named<RoleplayStatus>(Raw(json["status"])) ?? RoleplayStatus.None,
        };

        foreach (var (field, value) in Entries<ProfileField>(json["fields"]))
        {
            if (CharacterProfile.Clean(Raw(value), CharacterProfile.FieldLimit) is { Length: > 0 } text)
                profile.Fields[field] = text;
        }

        foreach (var (section, value) in Entries<ProfileSection>(json["sections"]))
        {
            if (CharacterProfile.Clean(Raw(value), CharacterProfile.SectionLimit, multiline: true) is { Length: > 0 } text)
                profile.Sections[section] = text;
        }

        foreach (var (trait, value) in Entries<ProfileTrait>(json["traits"]))
        {
            if (Number(value) is { } reach && reach != 0)
                profile.Traits[trait] = Math.Clamp(reach, -CharacterProfile.TraitReach, CharacterProfile.TraitReach);
        }

        foreach (var entry in (json["glances"] as JArray ?? []).OfType<JObject>())
        {
            var glance = new ProfileGlance
            {
                Icon = ProfileIcons.Valid(Number(entry["icon"]) ?? 0),
                Title = Text(entry, "title", CharacterProfile.GlanceTitleLimit),
                Text = Text(entry, "text", CharacterProfile.GlanceTextLimit, multiline: true),
            };
            if (!glance.IsEmpty && profile.Glances.Count < CharacterProfile.MaxGlances)
                profile.Glances.Add(glance);
        }

        return profile;
    }

    /// <summary>Text aus einer Eigenschaft, leer, wenn sie fehlt oder etwas anderes ist.</summary>
    public static string Text(JObject json, string key, int limit, bool multiline = false) =>
        CharacterProfile.Clean(Raw(json[key]), limit, multiline);

    /// <summary>Ein Wert, der mit seinem Namen gespeichert ist; Zahlen gelten nicht.</summary>
    public static T? Named<T>(string name) where T : struct, Enum =>
        Enum.TryParse<T>(name, out var value) && Enum.GetName(value) == name ? value : null;

    public static void Put(JObject json, string key, string text)
    {
        if (!string.IsNullOrWhiteSpace(text))
            json[key] = text.Trim();
    }

    private static string Raw(JToken? token) =>
        token is JValue { Type: JTokenType.String, Value: string text } ? text : string.Empty;

    private static int? Number(JToken? token) =>
        token is JValue { Type: JTokenType.Integer, Value: long and >= int.MinValue and <= int.MaxValue and var number }
            ? (int)number
            : null;

    private static void PutAll<T>(JObject json, string key, Dictionary<T, string> texts) where T : struct, Enum
    {
        var entries = new JObject();
        foreach (var (name, text) in texts.OrderBy(pair => pair.Key))
            Put(entries, name.ToString(), text);

        if (entries.Count > 0)
            json[key] = entries;
    }

    private static IEnumerable<(T Key, JToken Value)> Entries<T>(JToken? token) where T : struct, Enum
    {
        foreach (var property in (token as JObject)?.Properties() ?? [])
        {
            if (Named<T>(property.Name) is { } key)
                yield return (key, property.Value);
        }
    }
}
