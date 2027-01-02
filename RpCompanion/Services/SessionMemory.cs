using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Hält den Chat fest, während das Plugin für ein Update kurz nicht da ist. Er liegt nur im
/// Arbeitsspeicher des Spiels und ist mit ihm weg: Geflüstertes gehört nicht ungefragt auf die
/// Festplatte.
/// </summary>
public static class SessionMemory
{
    private const string Slot = "RpCompanion.Session";

    /// <summary>
    /// Als Bytes, denn nur was zu .NET selbst gehört, überlebt das Plugin. Ein eigenes Objekt hielte
    /// außerdem die alte Version im Speicher.
    /// </summary>
    public static void Keep(SessionSnapshot session) => AppDomain.CurrentDomain.SetData(Slot, session.ToBytes());

    /// <summary>Holt ihn einmalig ab; null, wenn das Spiel gerade erst gestartet ist.</summary>
    public static SessionSnapshot? Take(IPluginLog log)
    {
        var data = AppDomain.CurrentDomain.GetData(Slot) as byte[];
        AppDomain.CurrentDomain.SetData(Slot, null);
        if (data is null)
            return null;

        try
        {
            return SessionSnapshot.FromBytes(data);
        }
        catch (Exception ex)
        {
            // Welcher Art auch immer: Ohne den alten Chat geht es, ohne das Plugin nicht.
            log.Warning(ex, "Der Chat von vor dem Update ist nicht lesbar und beginnt leer.");
            return null;
        }
    }
}
