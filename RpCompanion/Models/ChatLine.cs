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

    /// <summary>Eine Zeile für die Textdatei, mit Uhrzeit und Kanal.</summary>
    public static string ForArchive(ChatEntry entry)
    {
        if (entry.IsDivider)
            return $"[{entry.Time:HH:mm}] ---- {entry.Text} ----";

        var readable = ChatLinks.WithWorldNames(entry, show: true);
        var channel = ChatChannels.LabelOf(ChatChannels.KindOf(entry.Type));
        return $"[{entry.Time:HH:mm}] [{channel}] {Format(readable, showWorld: true)}";
    }

    /// <summary>Was Menschen geschrieben haben; Kampf- und Systemmeldungen gehören nicht in die Datei.</summary>
    public static bool BelongsInArchive(XivChatType type) =>
        ChatChannels.KindOf(type) is not (ChatChannelKind.System or ChatChannelKind.Echo);
}
