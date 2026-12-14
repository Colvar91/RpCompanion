using System.Diagnostics;
using Dalamud.Plugin.Services;

namespace RpCompanion.Services;

/// <summary>
/// Misst das Zeichnen des Plugins und schreibt nur bei einem langsamen Bild eine Zeile ins
/// Protokoll: welcher Schritt wie lange brauchte und wie lange .NET dabei für die
/// Speicherbereinigung angehalten hat. So lassen sich einzelne Ruckler zuordnen.
/// </summary>
public static class FrameTiming
{
    // Ab hier meldet auch Dalamud einen Ruckler.
    private const double SlowMs = 100;
    private const int MaxSteps = 16;

    private static readonly Stopwatch Total = new();
    private static readonly Stopwatch Step = new();
    private static readonly (string Name, double Ms)[] Steps = new (string, double)[MaxSteps];
    private static int count;
    private static int gen0, gen1, gen2;
    private static TimeSpan pausedBefore;
    private static long lastReport;

    public static void Begin()
    {
        count = 0;
        gen0 = GC.CollectionCount(0);
        gen1 = GC.CollectionCount(1);
        gen2 = GC.CollectionCount(2);
        pausedBefore = GC.GetTotalPauseDuration();
        Total.Restart();
        Step.Restart();
    }

    /// <summary>Schließt einen Schritt ab; der Name muss eine feste Zeichenkette sein.</summary>
    public static void Mark(string name)
    {
        if (!Total.IsRunning)
            return;

        if (count < MaxSteps)
            Steps[count++] = (name, Step.Elapsed.TotalMilliseconds);

        Step.Restart();
    }

    public static void End(IPluginLog log)
    {
        Total.Stop();
        var total = Total.Elapsed.TotalMilliseconds;
        if (total < SlowMs)
            return;

        // Höchstens alle 30 Sekunden, damit ein Dauerproblem das Protokoll nicht flutet.
        var now = Environment.TickCount64;
        if (now - lastReport < 30_000)
            return;

        lastReport = now;
        var listed = 0d;
        var parts = new List<string>();
        for (var i = 0; i < count; i++)
        {
            parts.Add($"{Steps[i].Name} {Steps[i].Ms:F0} ms");
            listed += Steps[i].Ms;
        }

        parts.Add($"Rest {Math.Max(0, total - listed):F0} ms");
        var paused = (GC.GetTotalPauseDuration() - pausedBefore).TotalMilliseconds;
        log.Warning(
            $"Langsames Bild ({total:F0} ms): {string.Join(", ", parts)}; davon Speicherbereinigung {paused:F0} ms "
            + $"(gen0 +{GC.CollectionCount(0) - gen0}, gen1 +{GC.CollectionCount(1) - gen1}, gen2 +{GC.CollectionCount(2) - gen2}).");
    }
}
