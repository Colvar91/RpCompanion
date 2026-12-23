using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;

namespace RpCompanion.Services;

/// <summary>Findet Personen, die das Spiel gerade in der Umgebung geladen hat.</summary>
public static class NearbyPlayers
{
    /// <param name="worldId">Heimatwelt; 0, wenn sie unbekannt ist, dann zählt der Name allein.</param>
    public static IPlayerCharacter? FindPlayer(this IObjectTable objects, string name, uint worldId) =>
        objects.Named(name).FirstOrDefault(character => worldId == 0 || character.HomeWorld.RowId == worldId);

    /// <param name="world">Name der Heimatwelt; null, wenn sie unbekannt ist, dann zählt der Name allein.</param>
    public static IPlayerCharacter? FindPlayer(this IObjectTable objects, string name, string? world) =>
        objects.Named(name).FirstOrDefault(
            character => world is null || character.HomeWorld.ValueNullable?.Name.ExtractText() == world);

    private static IEnumerable<IPlayerCharacter> Named(this IObjectTable objects, string name) =>
        objects.OfType<IPlayerCharacter>().Where(character => character.Name.TextValue == name);
}
