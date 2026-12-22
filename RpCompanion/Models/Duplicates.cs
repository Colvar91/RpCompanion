namespace RpCompanion.Models;

/// <summary>
/// Fasst wiederholte gleiche Meldungen zu einer Zeile mit Zähler zusammen, etwa
/// dieselbe Systemmeldung mehrmals hintereinander.
/// </summary>
public static class Duplicates
{
    /// <summary>Was länger her ist, gilt als neue Meldung.</summary>
    public static readonly TimeSpan MaxGap = TimeSpan.FromMinutes(5);

    // So weit zurück wird gesucht, falls andere dazwischengeschrieben haben.
    private const int SearchDepth = 30;

    /// <summary>Index der gleichen Meldung, die <paramref name="next"/> wiederholt, sonst -1.</summary>
    public static int FindRepeated(IReadOnlyList<ChatEntry> entries, ChatEntry next)
    {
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

            // Nur die neueste Meldung dieses Absenders zählt; dazwischen Gesagtes trennt.
            return candidate.Text == next.Text && next.Time - candidate.LastTime <= MaxGap ? i : -1;
        }

        return -1;
    }

    public static ChatEntry Repeat(ChatEntry entry, ChatEntry next) => entry with
    {
        Repeats = entry.Repeats + 1,
        IsMention = entry.IsMention || next.IsMention,
        Distance = ChatRange.Closer(entry.Distance, next.Distance),
        LastId = next.LastId,
        LastTime = next.LastTime,
    };

    /// <summary>Der Zähler, der hinter der Zeile steht, sonst leer.</summary>
    public static string Suffix(ChatEntry entry) => entry.Repeats > 1 ? $"  ×{entry.Repeats}" : string.Empty;
}
