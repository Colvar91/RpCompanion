using Dalamud.Game.Chat;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Merkt sich die Kennungen der Personen im Chat. Nur damit öffnet das Spiel etwa den
/// Abenteurerpass von jemandem, der nicht in der Nähe ist. Siehe <see cref="PersonDirectory"/>.
/// Alles im Framework-Thread.
/// </summary>
public sealed unsafe class PersonIds : IDisposable
{
    private readonly IChatGui chatGui;
    private readonly IPlayerState playerState;
    private readonly IPluginLog log;
    private readonly PersonDirectory directory = new();
    private readonly Hook<RaptureLogModule.Delegates.AddMsgSourceEntry>? hook;

    public PersonIds(IChatGui chatGui, IGameInteropProvider interop, IPlayerState playerState, IPluginLog log)
    {
        this.chatGui = chatGui;
        this.playerState = playerState;
        this.log = log;

        chatGui.ChatMessageUnhandled += OnShown;
        chatGui.ChatMessageHandled += OnHidden;

        try
        {
            hook = interop.HookFromAddress<RaptureLogModule.Delegates.AddMsgSourceEntry>(
                (nint)RaptureLogModule.MemberFunctionPointers.AddMsgSourceEntry, Detour);
            hook.Enable();
        }
        catch (Exception ex)
        {
            // Etwa nach einem Spielupdate: Das Plugin soll trotzdem laufen.
            log.Warning(ex, "Personen im Chat sind nur in der Nähe erkennbar.");
        }
    }

    public PersonId? Find(PlayerLink player) => directory.Find(player.Name, player.World, player.WorldId);

    public void Clear() => directory.Clear();

    public IReadOnlyList<KnownPerson> Keep() => directory.Keep();

    public void Restore(IReadOnlyList<KnownPerson> persons) => directory.Restore(persons);

    public void Dispose()
    {
        hook?.Dispose();
        chatGui.ChatMessageHandled -= OnHidden;
        chatGui.ChatMessageUnhandled -= OnShown;
    }

    private void OnShown(IChatMessage message)
    {
        if (message.Sender.Payloads.OfType<PlayerPayload>().FirstOrDefault() is { } player)
            directory.Wrote(player.PlayerName, player.World.ValueNullable?.Name.ExtractText(), player.World.RowId);
        else
            directory.WroteNobody();
    }

    // Von einem Plugin unterdrückt: Eine Kennung dazu gehört nicht zur Nachricht davor.
    private void OnHidden(IChatMessage message) => directory.WroteNobody();

    private void Detour(
        RaptureLogModule* module, ulong contentId, ulong accountId, int messageIndex, ushort worldId, ushort chatType)
    {
        hook!.Original(module, contentId, accountId, messageIndex, worldId, chatType);

        try
        {
            directory.Identify(new PersonId(contentId, accountId), playerState.ContentId);
        }
        catch (Exception ex)
        {
            log.Error(ex, "Kennung zu einer Nachricht konnte nicht übernommen werden.");
        }
    }
}
