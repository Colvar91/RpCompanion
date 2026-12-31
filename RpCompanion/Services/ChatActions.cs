using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using RpCompanion.Models;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace RpCompanion.Services;

/// <summary>Was gerade möglich ist, wenn man eine Person anklickt.</summary>
/// <param name="HasPlate">Der Abenteurerpass lässt sich öffnen, auch wenn sie weit weg ist.</param>
/// <param name="CanName">Freundschaftsanfrage und Schwarze Liste gehen.</param>
/// <param name="CanMute">Die Stumme Liste geht.</param>
public readonly record struct PlayerReach(
    bool IsSelf, bool IsNearby, bool CanInvite, bool HasPlate, bool CanName, bool IsFriend, bool CanMute, bool IsMuted);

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
    PersonIds persons,
    NamePlaceholder names,
    IPluginLog log)
{
    private const uint HighQualityOffset = 1_000_000;

    // "Kundendienst" im Hauptmenü des Spiels.
    private const uint SupportDesk = 32;

    // Mehr als ein paar Wörter passen ohnehin nicht in den Wortfilter.
    private const int LongestTerm = 100;

    /// <summary>
    /// Befehle wie "/check" wirken nur auf Personen in der Nähe. Anderes geht auch von weitem,
    /// sobald jemand etwas geschrieben hat, siehe <see cref="PersonIds"/>.
    /// </summary>
    public Task<PlayerReach> ReachOf(PlayerLink player) => framework.RunOnFrameworkThread(() =>
    {
        var character = Find(player);
        var self = character is not null && character.Address == objects.LocalPlayer?.Address;
        var id = IdOf(player);
        var canMute = id.AccountId != 0 && player.WorldId != 0;
        return new PlayerReach(
            IsSelf: self,
            IsNearby: character is not null,
            CanInvite: character is not null || IsOnMyWorld(player) || id.ContentId != 0,
            HasPlate: character is not null || id.ContentId != 0,
            CanName: character is not null || names.Works(player),
            IsFriend: FriendId(player) is not null,
            CanMute: canMute,
            IsMuted: canMute && AgentMutelist.Instance()->IsMuted(id.AccountId));
    });

    /// <param name="input">Die Eingabe, unter der steht, falls der Befehl gerade nicht rauskann.</param>
    public void Invite(PlayerLink player, object input) => Run(() =>
    {
        // Auf der eigenen Welt genügt der Name. Sonst muss die Person vor einem stehen oder
        // ihre Kennung bekannt sein; Welt 0 heißt dabei: irgendeine andere als die eigene.
        if (IsOnMyWorld(player))
            InfoProxyPartyInvite.Instance()->InviteToParty(0, player.Name, (ushort)player.WorldId);
        else if (Target(player))
            chatSender.SendCommand("/invite <t>", input);
        else if (IdOf(player).ContentId is not 0 and var contentId)
            InfoProxyPartyInvite.Instance()->InviteToPartyContentId(contentId, 0);
    });

    public void SelectTarget(PlayerLink player) => Run(() => Target(player));

    /// <inheritdoc cref="Invite"/>
    public void Examine(PlayerLink player, object input) => Run(() =>
    {
        if (Target(player))
            chatSender.SendCommand("/check <t>", input);
    });

    /// <inheritdoc cref="Invite"/>
    public void SendFriendRequest(PlayerLink player, object input) => Run(() => AddTo("friendlist", player, input));

    /// <inheritdoc cref="Invite"/>
    public void Blacklist(PlayerLink player, object input) => Run(() => AddTo("blacklist", player, input));

    /// <summary>Setzt auf die Stumme Liste oder nimmt wieder herunter.</summary>
    public void Mute(PlayerLink player, bool mute) => Run(() =>
    {
        var id = IdOf(player);
        if (id.AccountId == 0)
            return;

        if (mute)
            AgentMutelist.Instance()->Add(id.AccountId, id.ContentId, player.Name, (short)player.WorldId);
        else
            AgentMutelist.Instance()->Remove(id.AccountId);
    });

    /// <summary>Öffnet den Wortfilter des Spiels mit dem Text als Vorschlag.</summary>
    public void FilterTerm(string text) => Run(() =>
        AgentTermFilter.Instance()->OpenNewFilterWindow(text.Length > LongestTerm ? text[..LongestTerm] : text));

    /// <summary>
    /// Öffnet den Kundendienst. Der Eintrag "Melden" aus dem Chat des Spiels hängt an dessen
    /// eigenen Chatzeilen; eine Funktion, um ihn für unsere aufzurufen, ist nicht bekannt.
    /// </summary>
    public void OpenSupportDesk() => Run(() => UIModule.Instance()->ExecuteMainCommand(SupportDesk));

    public void OpenAdventurerPlate(PlayerLink player) => Run(() =>
    {
        if (Find(player) is { } character)
            AgentCharaCard.Instance()->OpenCharaCard((GameObject*)character.Address);
        else if (IdOf(player).ContentId is not 0 and var contentId)
            AgentCharaCard.Instance()->OpenCharaCard(contentId);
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

    public static void OpenInBrowser(UrlLink link)
    {
        // Nur Webseiten, nie andere Protokolle.
        if (link.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || link.Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            Util.OpenLink(link.Url);
        }
    }

    private bool IsOnMyWorld(PlayerLink player) => objects.LocalPlayer?.CurrentWorld.RowId == player.WorldId;

    // Ohne Nummer der Welt entscheidet ihr Name, sonst träfe es jemand anderen, der genauso heißt.
    private IPlayerCharacter? Find(PlayerLink player) => player is { WorldId: 0, World.Length: > 0 }
        ? objects.FindPlayer(player.Name, player.World)
        : objects.FindPlayer(player.Name, player.WorldId);

    /// <summary>Die Kennung, wenn die Person in der Nähe ist, geschrieben hat oder befreundet ist; sonst 0.</summary>
    private PersonId IdOf(PlayerLink player)
    {
        if (Find(player) is { } character)
        {
            var nearby = (Character*)character.Address;
            return new PersonId(nearby->ContentId, nearby->AccountId);
        }

        return persons.Find(player) ?? FriendId(player) ?? default;
    }

    private static PersonId? FriendId(PlayerLink player)
    {
        var friends = InfoProxyFriendList.Instance();
        if (friends == null || player.WorldId == 0)
            return null;

        foreach (var friend in friends->CharDataSpan)
        {
            if (friend.HomeWorld == player.WorldId && friend.NameString == player.Name)
                return new PersonId(friend.ContentId, friend.AccountId);
        }

        return null;
    }

    /// <param name="list">Der Befehl der Liste, etwa "friendlist".</param>
    private void AddTo(string list, PlayerLink player, object input)
    {
        if ((Target(player) ? "<t>" : names.For(player)) is { } person)
            chatSender.SendCommand($"/{list} add {person}", input);
    }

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
