namespace RpCompanion.Models;

/// <summary>
/// Hält den Verlauf klein. Gespräche, Systemmeldungen und der Rest (Kampf, Beute, Handwerk)
/// haben je ihre eigene Obergrenze, damit ein Kampf weder das Gespräch davor noch eine
/// Anmeldung in der Gesellschaft verdrängt.
/// </summary>
public static class HistoryLimit
{
    public static void Apply(List<ChatEntry> entries, int limit)
    {
        limit = Math.Max(1, limit);
        Span<int> counts = stackalloc int[3];
        foreach (var entry in entries)
            counts[GroupOf(entry)]++;

        // Die ältesten ihrer Art gehen zuerst.
        for (var i = 0; i < entries.Count && (counts[0] > limit || counts[1] > limit || counts[2] > limit);)
        {
            var group = GroupOf(entries[i]);
            if (counts[group] > limit)
            {
                entries.RemoveAt(i);
                counts[group]--;
            }
            else
            {
                i++;
            }
        }
    }

    private static int GroupOf(ChatEntry entry) => ChatChannels.KindOf(entry.Type) switch
    {
        ChatChannelKind.System => 1,
        ChatChannelKind.Battle or ChatChannelKind.Other => 2,
        _ => 0,
    };
}
