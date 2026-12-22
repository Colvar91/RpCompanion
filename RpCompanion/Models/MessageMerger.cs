using System.Text;
using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Erkennt Fortsetzungen aufgeteilter Nachrichten und setzt sie zu einem Block
/// zusammen. Ohne Markierung im Text gilt als Fortsetzung: gleicher Absender und
/// Kanal, kurz nacheinander, und der vorige Teil war nahezu voll.
/// </summary>
public static class MessageMerger
{
    /// <summary>Kürzere Nachrichten gelten als abgeschlossen.</summary>
    public const int FullPartChars = 180;

    // Japanisch und Co. brauchen drei Bytes je Zeichen: Dort ist ein Teil schon mit
    // rund 165 Zeichen voll, weil das Spiel nach Bytes begrenzt.
    public const int FullPartBytes = 350;

    public static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(6);

    // So weit zurück wird gesucht, falls andere dazwischengeschrieben haben.
    private const int SearchDepth = 30;

    /// <summary>Index der Nachricht, die <paramref name="next"/> fortsetzt, sonst -1.</summary>
    public static int FindContinued(IReadOnlyList<ChatEntry> entries, ChatEntry next)
    {
        if (next.Type == XivChatType.StandardEmote || ChatChannels.IsGameMessage(next.Type))
            return -1;

        for (var i = entries.Count - 1; i >= 0 && i >= entries.Count - SearchDepth; i--)
        {
            var candidate = entries[i];

            // Über eine Trennlinie hinweg (neue Gruppe, neuer Inhalt) wird nichts angehängt.
            if (candidate.IsDivider)
                return -1;

            if (candidate.Type != next.Type
                || candidate.SenderName != next.SenderName
                || candidate.SenderWorld != next.SenderWorld)
            {
                continue;
            }

            // Nur die neueste Nachricht dieses Absenders kann fortgesetzt werden.
            return WasFull(candidate) && next.Time - candidate.LastTime <= MaxPause
                ? i
                : -1;
        }

        return -1;
    }

    private static bool WasFull(ChatEntry entry) =>
        entry.LastPartLength >= FullPartChars
        || Encoding.UTF8.GetByteCount(entry.Text.AsSpan(entry.Text.Length - entry.LastPartLength)) >= FullPartBytes;

    public static ChatEntry Merge(ChatEntry block, ChatEntry next)
    {
        // Japanisch wird ohne Leerzeichen geteilt und so auch wieder zusammengesetzt.
        var gap = MessageSplitter.Gap(block.Text, next.Text);
        return block with
        {
            Text = block.Text + gap + next.Text,
            IsMention = block.IsMention || next.IsMention,
            Distance = ChatRange.Closer(block.Distance, next.Distance),
            Links = [.. block.Links, .. ChatLinks.Shift(next.Links, block.Text.Length + gap.Length)],
            LastId = next.LastId,
            LastTime = next.LastTime,
            LastPartLength = next.LastPartLength,
        };
    }
}
