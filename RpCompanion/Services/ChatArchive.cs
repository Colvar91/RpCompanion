using System.Diagnostics;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Schreibt den Chat auf Wunsch in Textdateien: je Charakter ein Ordner, je Tag eine
/// Datei. Die Dateien bleiben auf diesem Rechner.
/// </summary>
public sealed class ChatArchive(string directory, IPluginLog log)
{
    // Ein dauerhaftes Problem (voller Datenträger) soll das Protokoll nicht füllen.
    private bool failureReported;

    public void Write(ChatEntry entry, string character)
    {
        if (!ChatLine.BelongsInArchive(entry.Type))
            return;

        try
        {
            var folder = Path.Combine(directory, SafeName(character));
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                Path.Combine(folder, ChatLine.ArchiveFile(entry.Time)),
                ChatLine.ForArchive(entry) + Environment.NewLine);
            failureReported = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!failureReported)
                log.Warning(ex, "Chatverlauf konnte nicht gespeichert werden.");

            failureReported = true;
        }
    }

    public void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(directory);
            Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Der Ordner konnte nicht geöffnet werden.");
        }
    }

    private static string SafeName(string name)
    {
        var safe = string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim(' ', '.');
        return safe.Length > 0 ? safe : "Chat";
    }
}
