using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>Der Neulings-Knopf des Spielchats, den unser Fenster verdeckt.</summary>
public sealed unsafe class NoviceNetwork(IFramework framework, IPlayerState player, IPluginLog log)
{
    // So meldet der Chat des Spiels einen Klick auf den Setzling.
    private const int ButtonEvent = 3;

    // Nach einem Spielupdate kennt Dalamud die Stellen womöglich noch nicht; dann kein Knopf.
    private bool unknown;

    public NoviceButton Button
    {
        get
        {
            if (unknown || !player.IsLoaded)
                return NoviceButton.None;

            try
            {
                var network = InfoProxyNoviceNetwork.Instance();
                return NoviceButtons.For(
                    network is not null && network->IsInNoviceNetwork,
                    player.IsMentor || player.IsNovice || player.IsReturner);
            }
            catch (Exception ex)
            {
                unknown = true;
                log.Error(ex, "Der Neulings-Chat ist nicht erreichbar.");
                return NoviceButton.None;
            }
        }
    }

    /// <summary>
    /// Wie ein Klick auf den Knopf des Spiels: Was geschieht, entscheidet das Spiel selbst,
    /// von der Nachfrage beim Beitreten bis zur Teilnehmerliste.
    /// </summary>
    public void Click() => framework.RunOnFrameworkThread(() =>
    {
        try
        {
            var chat = AgentChatLog.Instance();
            if (chat is null)
                return;

            var answer = new AtkValue();
            var clicked = new AtkValue { Type = AtkValueType.Int, Int = ButtonEvent };
            chat->ReceiveEvent(&answer, &clicked, 1, 0);
        }
        catch (Exception ex)
        {
            log.Error(ex, "Der Neulings-Knopf ließ sich nicht auslösen.");
        }
    });
}
