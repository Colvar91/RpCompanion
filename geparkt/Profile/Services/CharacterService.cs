using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Merkt sich den eigenen Charakter und den anvisierten Spieler. Spielspeicher wird
/// nur im Framework-Thread gelesen, die Fenster sehen fertige Kopien.
/// </summary>
public sealed class CharacterService : IDisposable
{
    private readonly IFramework framework;
    private readonly IPlayerState playerState;
    private readonly ITargetManager targetManager;

    public CharacterService(IFramework framework, IPlayerState playerState, ITargetManager targetManager)
    {
        this.framework = framework;
        this.playerState = playerState;
        this.targetManager = targetManager;

        framework.Update += OnFrameworkUpdate;
    }

    /// <summary>Der eingeloggte Charakter oder null.</summary>
    public CharacterId? Own { get; private set; }

    /// <summary>Der anvisierte Spielercharakter oder null.</summary>
    public CharacterId? Target { get; private set; }

    public void Dispose() => framework.Update -= OnFrameworkUpdate;

    private void OnFrameworkUpdate(IFramework _)
    {
        Own = playerState.IsLoaded
            ? Create(playerState.CharacterName, playerState.HomeWorld.ValueNullable?.Name.ExtractText(), Own)
            : null;

        Target = targetManager.Target is IPlayerCharacter player
            ? Create(player.Name.TextValue, player.HomeWorld.ValueNullable?.Name.ExtractText(), Target)
            : null;
    }

    private static CharacterId? Create(string name, string? world, CharacterId? previous)
    {
        if (name.Length == 0 || world is null)
            return null;

        // Unveränderte Werte behalten, um nicht in jedem Frame neu anzulegen.
        return previous?.Name == name && previous.World == world ? previous : new CharacterId(name, world);
    }
}
