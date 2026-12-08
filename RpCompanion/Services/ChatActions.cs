using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using RpCompanion.Models;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace RpCompanion.Services;

/// <summary>Was in der Umgebung möglich ist, wenn man eine Person anklickt.</summary>
public readonly record struct PlayerReach(bool IsSelf, bool IsNearby, bool CanInvite);

/// <summary>
/// Führt aus, was man im Chatverlauf anklickt. Alles läuft im Framework-Thread und
/// geht immer auf einen Klick des Nutzers zurück.
/// </summary>
public sealed unsafe class ChatActions(
    IFramework framework,
    IObjectTable objects,
    ITargetManager targets,
    IGameGui gameGui,
    ChatSender chatSender,
    IPluginLog log)
{
    private const uint HighQualityOffset = 1_000_000;

    /// <summary>Befehle wie "/check" wirken nur auf Personen in der Nähe.</summary>
    public Task<PlayerReach> ReachOf(PlayerLink player) => framework.RunOnFrameworkThread(() =>
    {
        var character = Find(player);
        var self = character is not null && character.Address == objects.LocalPlayer?.Address;
        return new PlayerReach(self, character is not null, character is not null || IsOnMyWorld(player));
    });

    public void Invite(PlayerLink player) => Run(() =>
    {
        // Auf der eigenen Welt genügt der Name, sonst muss die Person vor einem stehen.
        if (IsOnMyWorld(player))
            InfoProxyPartyInvite.Instance()->InviteToParty(0, player.Name, (ushort)player.WorldId);
        else if (Target(player))
            _ = chatSender.SendAsync("/invite <t>");
    });

    public void SelectTarget(PlayerLink player) => Run(() => Target(player));

    public void Examine(PlayerLink player) => Run(() =>
    {
        if (Target(player))
            _ = chatSender.SendAsync("/check <t>");
    });

    public void SendFriendRequest(PlayerLink player) => Run(() =>
    {
        if (Target(player))
            _ = chatSender.SendAsync("/friendlist add <t>");
    });

    public void OpenAdventurerPlate(PlayerLink player) => Run(() =>
    {
        if (Find(player) is { } character)
            AgentCharaCard.Instance()->OpenCharaCard((GameObject*)character.Address);
    });

    public void TryOn(uint itemId) => Run(() => AgentTryon.TryOn(0, itemId));

    public void FindInInventory(uint itemId) => Run(() => ItemFinderModule.Instance()->SearchForItem(itemId));

    public void SearchRecipe(uint itemId) => Run(() => AgentRecipeNote.Instance()->SearchRecipeByItemId(itemId));

    // Das Spiel schreibt <item> in sein Eingabefeld, von dort holen wir es in unseres.
    public void LinkItem(ItemLink item) => Run(() =>
        AgentChatLog.Instance()->LinkItem(item.IsHq ? item.ItemId + HighQualityOffset : item.ItemId));

    public void ShowOnMap(MapLink map) => Run(() =>
        gameGui.OpenMapWithMapLink(new MapLinkPayload(map.TerritoryId, map.MapId, map.RawX, map.RawY)));

    public void ShowPartyListing(PartyLink party) => Run(() =>
        AgentLookingForGroup.Instance()->OpenListing(party.ListingId));

    public void OpenInBrowser(UrlLink link)
    {
        // Nur Webseiten, nie andere Protokolle.
        if (link.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || link.Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            Util.OpenLink(link.Url);
        }
    }

    private bool IsOnMyWorld(PlayerLink player) => objects.LocalPlayer?.CurrentWorld.RowId == player.WorldId;

    // Welt 0: unbekannt, dann zählt der Name allein.
    private IPlayerCharacter? Find(PlayerLink player) => objects.OfType<IPlayerCharacter>().FirstOrDefault(
        character => (player.WorldId == 0 || character.HomeWorld.RowId == player.WorldId)
            && character.Name.TextValue == player.Name);

    private bool Target(PlayerLink player)
    {
        if (Find(player) is not { } character)
            return false;

        targets.Target = character;
        return true;
    }

    private void Run(Action action) => framework.RunOnFrameworkThread(() =>
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            log.Error(ex, "Aktion aus dem Chat fehlgeschlagen.");
        }
    });
}
