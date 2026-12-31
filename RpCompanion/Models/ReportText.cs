using System.Globalization;

namespace RpCompanion.Models;

/// <summary>Was der Kundendienst für eine Meldung braucht: wer, wann, wo und was.</summary>
public static class ReportText
{
    /// <param name="entry">Die gemeldete Nachricht; null, wenn es nur um die Person geht.</param>
    public static string For(PlayerLink player, ChatEntry? entry)
    {
        var person = player.World is { Length: > 0 } world ? $"{player.Name}@{world}" : player.Name;
        if (entry is null)
            return person;

        // Mit Zeitzone, denn der Kundendienst sitzt vielleicht in einer anderen.
        var time = entry.Time.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture);
        var channel = ChatChannels.LabelOf(ChatChannels.KindOf(entry.Type));
        var line = ChatLine.Format(ChatLinks.WithWorldNames(entry, show: true), showWorld: true);
        return $"{person}\n{time} [{channel}] {line}";
    }
}
