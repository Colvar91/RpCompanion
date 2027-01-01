namespace RpCompanion.Models;

/// <summary>
/// Welche Ansprachen man schon gelesen hat. Gilt für alle Tabs und Fenster zusammen, denn
/// dieselbe Nachricht steht oft in mehreren. Nicht gespeichert, wie der Verlauf selbst.
/// </summary>
public sealed class ReadMentions(Func<bool> reducedMotion)
{
    private const float FadeMilliseconds = 600;

    private readonly Dictionary<long, long> readAt = [];

    /// <param name="now">Zeit in Millisekunden, wie <see cref="Environment.TickCount64"/>.</param>
    public void Read(ChatEntry entry, long now)
    {
        if (entry.IsMention)
            readAt.TryAdd(entry.MentionId, now);
    }

    /// <summary>Die gelesenen unter diesen Nachrichten, für <see cref="Restore"/>.</summary>
    public IReadOnlyList<long> Among(IReadOnlyList<ChatEntry> entries) =>
        [.. entries.Where(entry => entry.IsMention && readAt.ContainsKey(entry.MentionId)).Select(entry => entry.MentionId)];

    /// <summary>Nach einem Update: Diese sind längst gelesen und abgeklungen.</summary>
    public void Restore(IReadOnlyList<long> mentions)
    {
        foreach (var mention in mentions)
            readAt.TryAdd(mention, 0);
    }

    /// <summary>Wie stark die Ansprache leuchtet: 1 ungelesen, 0 gelesen, dazwischen klingt sie ab.</summary>
    public float Glow(ChatEntry entry, long now)
    {
        if (!readAt.TryGetValue(entry.MentionId, out var at))
            return 1;

        return reducedMotion() ? 0 : 1 - Math.Clamp((now - at) / FadeMilliseconds, 0, 1);
    }
}
