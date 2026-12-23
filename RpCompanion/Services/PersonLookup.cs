using Dalamud.Plugin.Services;

namespace RpCompanion.Services;

/// <summary>Was man auf einen Blick über jemanden sieht, der gerade in der Nähe ist.</summary>
public sealed class PersonLookup(IObjectTable objects)
{
    /// <summary>Etwa "WMA 100 «Taverne»"; null, wenn die Person nicht in der Nähe ist.</summary>
    public string? Describe(string name, string? world)
    {
        if (objects.FindPlayer(name, world) is not { ClassJob.ValueNullable: { } job } character)
            return null;

        var guild = character.CompanyTag.TextValue;
        var text = $"{job.Abbreviation.ExtractText()} {character.Level}";
        return guild.Length > 0 ? $"{text} «{guild}»" : text;
    }
}
