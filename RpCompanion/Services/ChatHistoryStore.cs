using System.Text.Json;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Hält den Chatverlauf über Neustart, Absturz und Relog hinweg: je Charakter eine
/// Datei auf diesem Rechner mit den Nachrichten, die gerade im Speicher sind.
/// </summary>
/// <param name="enabled">Ist es abgeschaltet, wird nichts mehr geschrieben, auch nicht, was schon unterwegs war.</param>
public sealed class ChatHistoryStore(string directory, IPluginLog log, Func<bool> enabled)
{
    private const int FormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new() { IncludeFields = false };

    // Speichern läuft im Hintergrund; zwei Schreibvorgänge dürfen sich nicht überholen.
    private readonly Lock writing = new();
    private readonly Dictionary<string, long> written = [];

    public IReadOnlyList<ChatEntry> Load(string character)
    {
        var path = PathFor(character);
        if (!File.Exists(path))
            return [];

        try
        {
            var saved = JsonSerializer.Deserialize<Saved>(File.ReadAllText(path), JsonOptions);
            return saved is { Version: FormatVersion, Entries: { } entries }
                ? [.. entries.Where(entry => entry is not null)]
                : [];
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Lieber ohne Verlauf beginnen als gar nicht.
            log.Warning(ex, "Gespeicherter Chatverlauf ist nicht lesbar und wird übergangen.");
            return [];
        }
    }

    /// <param name="sequence">Steigt mit jedem Stand; ein älterer überschreibt nie einen neueren.</param>
    public void Save(string character, IReadOnlyList<ChatEntry> entries, long sequence)
    {
        lock (writing)
        {
            if (!enabled() || (written.TryGetValue(character, out var last) && last > sequence))
                return;

            written[character] = sequence;

            try
            {
                Directory.CreateDirectory(directory);
                var path = PathFor(character);

                // Erst vollständig daneben schreiben: Ein Absturz lässt die alte Datei heil.
                var temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(new Saved(FormatVersion, entries), JsonOptions));
                File.Move(temporary, path, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Warning(ex, "Chatverlauf konnte nicht gesichert werden.");
            }
        }
    }

    /// <summary>Beim Abschalten: nichts zurücklassen.</summary>
    public void DeleteAll()
    {
        lock (writing)
        {
            try
            {
                written.Clear();
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Warning(ex, "Gespeicherter Chatverlauf konnte nicht gelöscht werden.");
            }
        }
    }

    private string PathFor(string character) => Path.Combine(directory, ChatArchive.SafeName(character) + ".json");

    private sealed record Saved(int Version, IReadOnlyList<ChatEntry>? Entries);
}
