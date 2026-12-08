namespace RpCompanion.Models;

/// <summary>
/// Hält den Verlauf klein. System- und Kampfmeldungen haben ihre eigene Obergrenze,
/// damit ein Kampf nicht das Gespräch davor verdrängt.
/// </summary>
public static class HistoryLimit
{
    public static void Apply(List<ChatEntry> entries, int limit)
    {
        limit = Math.Max(1, limit);
        var chat = 0;
        var system = 0;
        foreach (var entry in entries)
        {
            if (IsSystem(entry))
                system++;
            else
                chat++;
        }

        // Die ältesten ihrer Art gehen zuerst.
        for (var i = 0; i < entries.Count && (chat > limit || system > limit);)
        {
            if (IsSystem(entries[i]) && system > limit)
            {
                entries.RemoveAt(i);
                system--;
            }
            else if (!IsSystem(entries[i]) && chat > limit)
            {
                entries.RemoveAt(i);
                chat--;
            }
            else
            {
                i++;
            }
        }
    }

    private static bool IsSystem(ChatEntry entry) => ChatChannels.KindOf(entry.Type) == ChatChannelKind.System;
}
