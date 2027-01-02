using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace RpCompanion.Services;

/// <summary>Was der Chat des Spiels selbst über sich weiß.</summary>
public static unsafe class GameLog
{
    /// <summary>Wie viele Zeilen seit dem Einloggen ankamen; null, wenn das Spiel es nicht verrät.</summary>
    public static int? Lines
    {
        get
        {
            try
            {
                var log = RaptureLogModule.Instance();
                return log is null ? null : log->LogMessageCount;
            }
            catch (Exception)
            {
                // Nach einem Spielupdate kennt Dalamud die Stelle womöglich noch nicht.
                return null;
            }
        }
    }
}
