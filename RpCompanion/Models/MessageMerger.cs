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

    public static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(6);

    // So weit zurück wird gesucht, falls andere dazwischengeschrieben haben.
    private const int SearchDepth = 30;

    /// <summary>Index der Nachricht, die <paramref name="next"/> fortsetzt, sonst -1.</summary>
    public static int FindContinued(IReadOnlyList<ChatEntry> entries, ChatEntry next)
    {
        if (next.Type == XivChatType.StandardEmote || ChatChannels.KindOf(next.Type) == ChatChannelKind.System)
            return -1;

        for (var i = entries.Count - 1; i >= 0 && i >= entries.Count - SearchDepth; i--)
        {
            var candidate = entries[i];
            if (candidate.Type != next.Type
                || candidate.SenderName != next.SenderName
                || candidate.SenderWorld != next.SenderWorld)
            {
                continue;
            }

            // Nur die neueste Nachricht dieses Absenders kann fortgesetzt werden.
            return candidate.LastPartLength >= FullPartChars && next.Time - candidate.LastTime <= MaxPause
                ? i
                : -1;
        }

        return -1;
    }

    public static ChatEntry Merge(ChatEntry block, ChatEntry next) => block with
    {
        Text = $"{block.Text} {next.Text}",
        IsMention = block.IsMention || next.IsMention,
        Links = [.. block.Links, .. ChatLinks.Shift(next.Links, block.Text.Length + 1)],
        LastId = next.LastId,
        LastTime = next.LastTime,
        LastPartLength = next.LastPartLength,
    };
}
