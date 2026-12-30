using System.Globalization;
using Dalamud.Plugin.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Speichert die Profile in einer eigenen Datei neben den Einstellungen. So kann eine Version
/// ohne Profile sie nicht überschreiben.
/// </summary>
public sealed class ProfileStore
{
    private readonly string path;
    private readonly IPluginLog log;
    private string saved = string.Empty;

    // Die Datei ist da, aber weder zu lesen noch zu sichern: Dann lieber nichts speichern.
    private bool protectedFile;

    // Ein dauerhaftes Problem (voller Datenträger) soll das Protokoll nicht füllen.
    private bool failureReported;

    public ProfileStore(string path, IPluginLog log)
    {
        this.path = path;
        this.log = log;
        Book = Load();
    }

    public ProfileBook Book { get; }

    /// <summary>Schreibt nur, wenn sich wirklich etwas geändert hat.</summary>
    public void Save()
    {
        Book.Changed();
        var text = Book.Write().ToString(Formatting.Indented);
        if (protectedFile || text == saved)
            return;

        try
        {
            // Erst daneben schreiben: Stürzt das Spiel dabei ab, bleibt die alte Datei ganz.
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var draft = path + ".tmp";
            File.WriteAllText(draft, text);
            File.Move(draft, path, overwrite: true);
            saved = text;
            failureReported = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!failureReported)
                log.Warning(ex, "Profile konnten nicht gespeichert werden.");

            failureReported = true;
        }
    }

    private ProfileBook Load()
    {
        try
        {
            if (!File.Exists(path))
                return new ProfileBook();

            var text = File.ReadAllText(path);
            var book = ProfileBook.Read(JObject.Parse(text));
            saved = text;
            return book;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            log.Error(ex, "Profile konnten nicht gelesen werden.");
            protectedFile = !KeepUnreadable();
            return new ProfileBook();
        }
    }

    /// <summary>Das nächste Speichern überschriebe die Datei; vielleicht lässt sie sich noch retten.</summary>
    private bool KeepUnreadable()
    {
        try
        {
            File.Copy(path, $"{path}.{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.broken", overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warning(ex, "Die unlesbare Profildatei konnte nicht gesichert werden, Profile werden nicht gespeichert.");
            return false;
        }
    }
}
