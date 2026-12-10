using Dalamud.Game.Text;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Tests;

/// <summary>Den Verlauf sichern und nach einem Neustart zurückholen.</summary>
public static class HistoryTests
{
    public static void Run()
    {
        RoundTrip();
        OlderNeverOverwritesNewer();
        SwitchedOff();
        DamagedFile();
        Numbering();
    }

    private static ChatEntry Sample() =>
        new ChatEntry(7, new DateTime(2026, 12, 9, 21, 14, 0), XivChatType.CustomEmote, "Aria Wind", "Shiva", "zeigt auf die Karte und lacht")
        {
            LastId = 9,
            Repeats = 2,
            IsMention = true,
            SenderWorldId = 67,
            Links =
            [
                new ItemLink(0, 5, 4567, true),
                new PlayerLink(6, 3, "Bo Stone", "Odin", 66),
                new MapLink(10, 4, 132, 2, 100, -200),
                new PartyLink(15, 3, 42),
                new UrlLink(19, 5, "https://example.org"),
            ],
        };

    private static void InTemp(string name, Action<string> test)
    {
        var directory = Directory.CreateTempSubdirectory(name).FullName;
        try
        {
            test(directory);
        }
        finally
        {
            // "Abschalten" räumt den Ordner selbst weg.
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static void RoundTrip() => InTemp("rpc-verlauf", directory =>
    {
        var store = new ChatHistoryStore(directory, null!, () => true);
        store.Save("Aria Wind Shiva", [Sample()], 1);

        var read = store.Load("Aria Wind Shiva");
        Check.Equal("Verlauf: eine Nachricht", read.Count, 1);
        var entry = read[0];
        Check.Equal("Verlauf: Text", entry.Text, "zeigt auf die Karte und lacht");
        Check.Equal("Verlauf: Kanal", entry.Type, XivChatType.CustomEmote);
        Check.Equal("Verlauf: Welt", entry.SenderWorld, "Shiva");
        Check.Equal("Verlauf: Zeit", entry.Time, new DateTime(2026, 12, 9, 21, 14, 0));
        Check.True("Verlauf: Zähler und Ansprache", entry.Repeats == 2 && entry.IsMention);
        Check.Equal("Verlauf: alle Links", entry.Links.Count, 5);
        Check.Equal("Verlauf: Gegenstand", entry.Links[0], new ItemLink(0, 5, 4567, true));
        Check.Equal("Verlauf: Karte", entry.Links[2], new MapLink(10, 4, 132, 2, 100, -200));
        Check.Equal("Verlauf: Adresse", entry.Links[4], new UrlLink(19, 5, "https://example.org"));
        Check.Equal("Verlauf: anderer Charakter hat keinen", store.Load("Bo Stone Odin").Count, 0);
    });

    private static void OlderNeverOverwritesNewer() => InTemp("rpc-reihenfolge", directory =>
    {
        var store = new ChatHistoryStore(directory, null!, () => true);
        store.Save("A", [Sample() with { Text = "neu" }], 5);
        store.Save("A", [Sample() with { Text = "alt" }], 4);
        Check.Equal("Verlauf: älterer Stand überschreibt nicht", store.Load("A")[0].Text, "neu");
    });

    private static void SwitchedOff() => InTemp("rpc-aus", directory =>
    {
        var on = true;
        var store = new ChatHistoryStore(directory, null!, () => on);
        store.Save("A", [Sample()], 1);

        on = false;
        store.DeleteAll();
        store.Save("A", [Sample()], 2);
        Check.True("Verlauf: aus heißt gelöscht und nichts Neues", store.Load("A").Count == 0 && !Directory.Exists(directory));
    });

    private static void DamagedFile() => InTemp("rpc-kaputt", directory =>
    {
        File.WriteAllText(Path.Combine(directory, "A.json"), "{ kaputt");
        var warnings = 0;
        var store = new ChatHistoryStore(directory, CountingLog.Create(() => warnings++), () => true);
        Check.True("Verlauf: kaputte Datei, leerer Anfang", store.Load("A").Count == 0 && warnings == 1);
    });

    private static void Numbering()
    {
        var restored = ChatLogService.Restored([Sample() with { Text = "eins" }, Sample() with { Text = "zwei" }]);
        Check.Equal("Verlauf: negative Nummern", string.Join(",", restored.Select(e => $"{e.Id}/{e.LastId}")), "-2/-2,-1/-1");
        Check.True("Verlauf: als wiederhergestellt erkennbar", restored.All(e => e.IsRestored));
        Check.True("Verlauf: Neues nicht", !new ChatEntry(1, DateTime.Now, XivChatType.Say, "A B", null, "x").IsRestored);
    }
}

/// <summary>Ein Protokoll, das nur mitzählt, wie oft gewarnt wurde.</summary>
public class CountingLog : System.Reflection.DispatchProxy
{
    private Action? warned;

    public static Dalamud.Plugin.Services.IPluginLog Create(Action warned)
    {
        var log = Create<Dalamud.Plugin.Services.IPluginLog, CountingLog>();
        ((CountingLog)(object)log).warned = warned;
        return log;
    }

    protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args)
    {
        if (method?.Name == "Warning")
            warned?.Invoke();

        return method?.ReturnType is { IsValueType: true } type && type != typeof(void) ? Activator.CreateInstance(type) : null;
    }
}
