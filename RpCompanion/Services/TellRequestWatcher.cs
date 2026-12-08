using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;

namespace RpCompanion.Services;

/// <summary>
/// Bemerkt, wenn jemand im Spiel "Flüstern" wählt (Rechtsklick auf eine Figur, in der
/// Freundesliste, Gruppenliste ...). Das Spiel stellt dann nur seinen eigenen, hier
/// abgeschalteten Chat um; ohne diesen Hinweis ginge der Text in den alten Kanal.
/// </summary>
public sealed unsafe class TellRequestWatcher : IDisposable
{
    private readonly IPluginLog log;
    private readonly Action<string, string?> requested;
    private readonly Hook<RaptureShellModule.Delegates.SetContextTellTarget>? hook;

    /// <param name="requested">Name und Welt der Person, an die geflüstert werden soll.</param>
    public TellRequestWatcher(IGameInteropProvider interop, IPluginLog log, Action<string, string?> requested)
    {
        this.log = log;
        this.requested = requested;

        try
        {
            hook = interop.HookFromAddress<RaptureShellModule.Delegates.SetContextTellTarget>(
                (nint)RaptureShellModule.MemberFunctionPointers.SetContextTellTarget, Detour);
            hook.Enable();
        }
        catch (Exception ex)
        {
            // Etwa nach einem Spielupdate: Das Plugin soll trotzdem laufen.
            log.Warning(ex, "\"Flüstern\" aus Spielmenüs kann nicht erkannt werden.");
        }
    }

    public void Dispose() => hook?.Dispose();

    private bool Detour(
        RaptureShellModule* shell,
        Utf8String* playerName,
        Utf8String* worldName,
        ushort worldId,
        ulong accountId,
        ulong contentId,
        ushort reason,
        bool setChatType)
    {
        try
        {
            // Nur Name und Welt; die Kennungen fremder Spieler werden nicht angefasst.
            var name = playerName == null ? string.Empty : playerName->ToString();
            if (name.Length > 0)
            {
                log.Information("\"Flüstern\" aus einem Spielmenü übernommen.");
                requested(name, worldName == null ? null : worldName->ToString());
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "Flüsterziel konnte nicht übernommen werden.");
        }

        return hook!.Original(shell, playerName, worldName, worldId, accountId, contentId, reason, setChatType);
    }
}
