namespace RpCompanion.Models;

/// <summary>
/// Hält den Verlauf klein. Gespräche, seltene Meldungen (System, Gesellschaft, Würfeln) und
/// der laute Rest (Kampf, Fehler, Beute, Handwerk) haben je ihre eigene Obergrenze, damit
/// ein Kampf weder das Gespräch davor noch eine Anmeldung in der Gesellschaft verdrängt.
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
        ChatChannelKind.System or ChatChannelKind.CompanyNotice or ChatChannelKind.NoviceNotice
            or ChatChannelKind.Alarm or ChatChannelKind.Dice => 1,
        _ when ChatChannels.IsGameMessage(entry.Type) => 2,
        _ => 0,
    };
}
