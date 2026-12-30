using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Das Menü zu einem angeklickten Namen, Link oder einer Nachricht. Wer neben die
/// Links klickt, bekommt die Aktionen zur Person, die geschrieben hat.
/// </summary>
/// <param name="input">Die Eingabe im selben Fenster. Kann ein Befehl nicht raus, steht dort, warum.</param>
/// <param name="showProfile">Öffnet das RP-Profil einer Person.</param>
public sealed class ChatMenu(
    ChatActions actions, ItemInfoService items, NameMask mask, Configuration configuration, ChatInputBar input,
    Action<string, string?> showProfile)
{
    private const string PopupId = "##chatmenu";

    private ChatLink? link;
    private ChatEntry? entry;
    private Task<PlayerReach>? reach;

    /// <summary>Im selben Fensterbereich aufrufen, in dem auch gezeichnet wird.</summary>
    public void Open(ChatLink? clickedLink, ChatEntry clickedEntry)
    {
        link = clickedLink ?? ChatLinks.SenderOf(clickedEntry);
        entry = clickedEntry;
        reach = link is PlayerLink player ? actions.ReachOf(player) : null;
        ImGui.OpenPopup(PopupId);
    }

    /// <summary>Nur die Aktionen zu dieser Person, ohne eine Nachricht von ihr.</summary>
    public void OpenPerson(PlayerLink player)
    {
        link = player;
        entry = null;
        reach = actions.ReachOf(player);
        ImGui.OpenPopup(PopupId);
    }

    /// <param name="whisper">Öffnet das Flüstergespräch mit dieser Person; null, wenn man schon darin ist.</param>
    public void Draw(Action<PlayerLink>? whisper)
    {
        using var spacing = Theme.PushMenuSpacing();
        using var popup = ImRaii.Popup(PopupId);
        if (!popup.Success)
            return;

        switch (link)
        {
            case PlayerLink player:
                DrawPlayer(player, whisper);
                break;
            case ItemLink item:
                DrawItem(item);
                break;
            case MapLink map:
                if (ImGui.Selectable(L.ShowOnMap))
                    actions.ShowOnMap(map);
                break;
            case PartyLink party:
                if (ImGui.Selectable(L.ShowPartyListing))
                    actions.ShowPartyListing(party);
                break;
            case UrlLink url:
                // Die ganze Adresse zeigen, bevor jemand sie öffnet.
                ImGui.TextDisabled(url.Url);
                if (ImGui.Selectable(L.OpenInBrowser))
                    ChatActions.OpenInBrowser(url);
                if (ImGui.Selectable(L.CopyAddress))
                    ImGui.SetClipboardText(url.Url);
                break;
        }

        if (entry is null)
            return;

        if (link is not null)
            ImGui.Separator();

        if (ImGui.Selectable(L.CopyMessage))
            ImGui.SetClipboardText(mask.TextToCopy(entry, configuration.ShowWorldNames));
    }

    private void DrawPlayer(PlayerLink player, Action<PlayerLink>? whisper)
    {
        var fullName = player.World is { Length: > 0 } world ? $"{player.Name}@{world}" : player.Name;

        // Auch im Menü kein echter Name, solange er verborgen ist.
        ImGui.TextDisabled(mask.Enabled ? mask.Name(player.Name) : fullName);

        var possible = reach is { IsCompletedSuccessfully: true } ? reach.Result : default;

        // Bei einem selbst bleibt nur, was Sinn ergibt.
        // Ausgegraut statt weggelassen, damit niemand die Funktion vermisst.
        if (possible.IsSelf)
            ImGui.TextDisabled(L.TellNotToSelf);
        else if (whisper is not null && ImGui.Selectable(L.PresetName(TabPreset.Tell)))
            whisper(player);

        if (ImGui.Selectable(L.RpProfile))
            showProfile(player.Name, player.World);

        if (possible.CanInvite && !possible.IsSelf && ImGui.Selectable(L.InviteToParty))
            actions.Invite(player, input);

        if (possible.IsSelf)
        {
            if (ImGui.Selectable(L.AdventurerPlate))
                actions.OpenAdventurerPlate(player);
        }
        else if (possible.IsNearby)
        {
            if (ImGui.Selectable(L.TargetPlayer))
                actions.SelectTarget(player);
            if (ImGui.Selectable(L.Examine))
                actions.Examine(player, input);
            if (ImGui.Selectable(L.AdventurerPlate))
                actions.OpenAdventurerPlate(player);
            if (ImGui.Selectable(L.FriendRequest))
                actions.SendFriendRequest(player, input);
        }

        if (ImGui.Selectable(L.CopyName))
            ImGui.SetClipboardText(mask.Enabled ? mask.Name(player.Name) : fullName);
    }

    private void DrawItem(ItemLink item)
    {
        var info = items.Get(item.ItemId, item.IsHq);
        if (info is not null)
            ImGui.TextDisabled(info.Name);

        // Questgegenstände kann man weder anprobieren noch suchen.
        if (info is { IsEventItem: false })
        {
            if (info.IsEquipment && ImGui.Selectable(L.TryOn))
                actions.TryOn(item.ItemId);
            if (ImGui.Selectable(L.FindInInventory))
                actions.FindInInventory(item.ItemId);
            if (ImGui.Selectable(L.SearchRecipe))
                actions.SearchRecipe(item.ItemId);
            if (ImGui.Selectable(L.LinkInChat))
                actions.LinkItem(item);
        }

        if (info is not null && ImGui.Selectable(L.CopyName))
            ImGui.SetClipboardText(info.Name);
    }
}
