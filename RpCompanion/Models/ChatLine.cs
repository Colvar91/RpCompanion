using System.Globalization;
using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>Wie eine Nachricht als Zeile geschrieben wird, im Fenster wie in der Textdatei.</summary>
public static class ChatLine
{
    public static string Format(ChatEntry entry, bool showWorld)
    {
        var sender = entry.SenderName;
        if (showWorld && sender.Length > 0 && entry.SenderWorld is { Length: > 0 } world)
            sender = $"{sender} ({world})";

        return entry.Type switch
        {
            _ when sender.Length == 0 => entry.Text,
            // Bei Standard-Emotes enthält der Text den Namen bereits.
            XivChatType.StandardEmote => entry.Text,
            XivChatType.CustomEmote => $"{sender} {entry.Text}",
            XivChatType.TellOutgoing => $">> {sender}: {entry.Text}",
            XivChatType.TellIncoming => $"{sender} >> {entry.Text}",
            _ => $"{sender}: {entry.Text}",
        };
    }

    /// <summary>Im Messenger: Wer gemeint ist, steht schon über dem Gespräch, vorn reicht ein kurzer Name.</summary>
    public static string Dialog(ChatEntry entry, string speaker) => $"{speaker}: {entry.Text}";

    /// <summary>
    /// Die Textdatei eines Tages. Überall gleich benannt; nach dem Kalender des Rechners stünde
    /// dort etwa auf Thailändisch das Jahr 2569.
    /// </summary>
    public static string ArchiveFile(DateTime day) =>
        day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".txt";

    /// <summary>Eine Zeile für die Textdatei, mit Uhrzeit und Kanal.</summary>
    public static string ForArchive(ChatEntry entry)
    {
        var time = entry.Time.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (entry.IsDivider)
            return $"[{time}] ---- {entry.Text} ----";

        var readable = ChatLinks.WithWorldNames(entry, show: true);
        var channel = ChatChannels.LabelOf(ChatChannels.KindOf(entry.Type));
        return $"[{time}] [{channel}] {Format(readable, showWorld: true)}";
    }

    /// <summary>Was Menschen geschrieben haben; Kampf- und Systemmeldungen gehören nicht in die Datei.</summary>
    public static bool BelongsInArchive(XivChatType type) =>
        type != XivChatType.Echo && !ChatChannels.IsGameMessage(type);
}
