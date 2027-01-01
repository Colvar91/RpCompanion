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
public sealed class ChatMenu(
    ChatActions actions, ItemInfoService items, NameMask mask, Configuration configuration, ChatInputBar input)
{
    private const string PopupId = "##chatmenu";

    private ChatLink? link;
    private ChatEntry? entry;
    private string? selected;
    private Task<PlayerReach>? reach;

    /// <summary>Im selben Fensterbereich aufrufen, in dem auch gezeichnet wird.</summary>
    /// <param name="selectedText">Was im Verlauf gerade markiert ist.</param>
    public void Open(ChatLink? clickedLink, ChatEntry clickedEntry, string? selectedText = null)
    {
        link = clickedLink ?? ChatLinks.SenderOf(clickedEntry);
        entry = clickedEntry;
        selected = selectedText;
        reach = link is PlayerLink player ? actions.ReachOf(player) : null;
        ImGui.OpenPopup(PopupId);
    }

    /// <summary>Nur die Aktionen zu dieser Person, ohne eine Nachricht von ihr.</summary>
    public void OpenPerson(PlayerLink player)
    {
        link = player;
        entry = null;
        selected = null;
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

        // Ganz oben: Wer erst markiert und dann rechts klickt, will meist genau das.
        if (!string.IsNullOrEmpty(selected))
        {
            if (ImGui.Selectable(L.CopySelection))
                ImGui.SetClipboardText(selected);

            ImGui.Separator();
        }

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

        if (possible.CanInvite && !possible.IsSelf && ImGui.Selectable(L.InviteToParty))
            actions.Invite(player, input);

        if (possible.HasPlate)
        {
            if (ImGui.Selectable(L.AdventurerPlate))
                actions.OpenAdventurerPlate(player);
        }
        else
        {
            ImGui.TextDisabled(L.AdventurerPlate);
            Explain(L.AdventurerPlateNotYet);
        }

        if (!possible.IsSelf)
            DrawOthers(player, possible);

        if (ImGui.Selectable(L.CopyName))
            ImGui.SetClipboardText(mask.Enabled ? mask.Name(player.Name) : fullName);
    }

    /// <summary>Was nur bei anderen Sinn ergibt.</summary>
    private void DrawOthers(PlayerLink player, PlayerReach possible)
    {
        if (possible is { CanName: true, IsFriend: false } && ImGui.Selectable(L.FriendRequest))
            actions.SendFriendRequest(player, input);

        if (possible.IsNearby)
        {
            if (ImGui.Selectable(L.TargetPlayer))
                actions.SelectTarget(player);
            if (ImGui.Selectable(L.Examine))
                actions.Examine(player, input);
        }

        ImGui.Separator();
        DrawBlocking(player, possible);

        // Mit echtem Namen, auch wenn er gerade verborgen ist: Sonst hilft die Meldung niemandem.
        var report = ImGui.Selectable(L.Report);
        Explain(L.ReportHint);
        if (report)
        {
            ImGui.SetClipboardText(ReportText.For(player, entry));
            actions.OpenSupportDesk();
        }

        ImGui.Separator();
    }

    private void DrawBlocking(PlayerLink player, PlayerReach possible)
    {
        if (!possible.CanName && !possible.CanMute && entry is null)
            return;

        using var menu = ImRaii.Menu(L.BlockFunctions);
        if (!menu.Success)
            return;

        if (possible.CanName && ImGui.Selectable(L.AddToBlacklist))
            actions.Blacklist(player, input);
        if (possible.CanMute && ImGui.Selectable(possible.IsMuted ? L.RemoveFromMuteList : L.AddToMuteList))
            actions.Mute(player, !possible.IsMuted);
        if (entry is not null && ImGui.Selectable(L.AddToTermFilter))
            actions.FilterTerm(entry.Text);
    }

    private static void Explain(string text)
    {
        if (ImGui.IsItemHovered())
            Theme.Tooltip(text);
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
