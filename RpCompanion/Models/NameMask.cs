using System.Runtime.CompilerServices;
using System.Text;

namespace RpCompanion.Models;

/// <summary>
/// Macht Namen anderer Spieler für Screenshots unkenntlich. Jede Person bekommt für die
/// Sitzung einen festen Decknamen ("Person A"), damit Gespräche lesbar bleiben. Ersetzt
/// werden Absender, verlinkte Namen und Namen, die im Text stehen; der eigene Name bleibt.
/// Nur die Anzeige ändert sich, Aktionen wie Flüstern gehen weiter an die echte Person.
/// </summary>
public sealed class NameMask
{
    // Auch kurze Vornamen wie "Bo" verraten jemanden; gesucht wird nur mit großem Anfangsbuchstaben.
    private const int ShortestPart = 2;

    private readonly Dictionary<string, string> pseudonyms = new(StringComparer.Ordinal);

    // Vor- und Nachnamen, die im Text vorkommen können; null, wenn mehrere Personen so heißen.
    private readonly Dictionary<string, string?> parts = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<ChatEntry, Masked> cache = new();
    private readonly Func<string> word;

    private string? ownName;
    private object? learnedFrom;
    private int version;
    private bool enabled;

    /// <param name="word">Das Wort vor dem Buchstaben, etwa "Person".</param>
    public NameMask(Func<string> word) => this.word = word;

    public bool Enabled
    {
        get => enabled;
        set
        {
            if (enabled == value)
                return;

            enabled = value;
            version++;
        }
    }

    /// <summary>Der eigene Name bleibt sichtbar.</summary>
    public string? OwnName
    {
        get => ownName;
        set
        {
            if (ownName == value)
                return;

            ownName = value;
            version++;
        }
    }

    /// <summary>Beim Ausloggen: Decknamen neu vergeben.</summary>
    public void Clear()
    {
        pseudonyms.Clear();
        parts.Clear();
        learnedFrom = null;
        version++;
    }

    /// <summary>Lernt alle Personen aus dem Verlauf; nur nach Änderungen wirklich Arbeit.</summary>
    public void Learn(IReadOnlyList<ChatEntry> entries)
    {
        if (!enabled || ReferenceEquals(entries, learnedFrom))
            return;

        learnedFrom = entries;
        foreach (var entry in entries)
            Know(entry);
    }

    /// <summary>Wie der Name angezeigt wird.</summary>
    public string Name(string name)
    {
        if (!enabled || name.Length == 0 || IsOwn(name))
            return name;

        // Wird der eigene Name gerade erst bekannt, bekommt er keinen Decknamen.
        Know(name);
        return pseudonyms.TryGetValue(name, out var pseudonym) ? pseudonym : name;
    }

    /// <summary>
    /// Text zum Kopieren, genau wie er angezeigt wird: Mit verborgenen Namen gehen auch hier
    /// nur die Decknamen raus.
    /// </summary>
    public string TextToCopy(ChatEntry entry, bool showWorld) => Apply(entry, showWorld).Text;

    /// <summary>
    /// Die Nachricht, wie sie angezeigt wird, samt aufbereiteten Weltnamen. Bei Decknamen
    /// fallen die Welten der Personen weg, sie verraten zu viel.
    /// </summary>
    public ChatEntry Apply(ChatEntry entry, bool showWorld)
    {
        if (!enabled)
            return ChatLinks.WithWorldNames(entry, showWorld);

        if (cache.TryGetValue(entry, out var known) && known.Version == version && known.ShowWorld == showWorld)
            return known.Entry;

        // Alle Beteiligten kennen, bevor ersetzt wird: Wer seinen Namen selbst schreibt, stünde
        // sonst beim ersten Mal lesbar da.
        Know(entry);

        // Erst die Welten an die Links hängen, damit sie mit dem Namen verschwinden.
        var masked = Mask(ChatLinks.WithWorldNames(entry, showWorld));
        cache.AddOrUpdate(entry, new Masked(version, showWorld, masked));
        return masked;
    }

    /// <summary>Der eigene Name, auch abgekürzt angezeigt ("A. Wind").</summary>
    private bool IsOwn(string name) =>
        ownName is not null && (name == ownName || Models.OwnName.Matches(name, ownName));

    private void Know(ChatEntry entry)
    {
        foreach (var player in entry.Links.OfType<PlayerLink>())
            Know(player.Name);

        if (ChatLinks.SenderOf(entry) is { } sender)
            Know(sender.Name);
    }

    private void Know(string name)
    {
        if (name.Length == 0 || IsOwn(name) || pseudonyms.ContainsKey(name))
            return;

        pseudonyms[name] = $"{word()} {Letters(pseudonyms.Count)}";
        version++;

        var own = ownName?.Split(' ') ?? [];
        foreach (var part in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Length < ShortestPart || own.Contains(part, StringComparer.Ordinal))
                continue;

            parts[part] = parts.TryGetValue(part, out var other) && other != name ? null : name;
        }
    }

    /// <summary>A bis Z, danach AA, AB und so weiter.</summary>
    private static string Letters(int index)
    {
        var text = new StringBuilder();
        for (index++; index > 0; index = (index - 1) / 26)
            text.Insert(0, (char)('A' + (index - 1) % 26));

        return text.ToString();
    }

    private ChatEntry Mask(ChatEntry entry)
    {
        var text = entry.Text;
        var cuts = new List<(int Start, int Length, string With)>();

        // Verlinkte Namen als Ganzes, samt angehängter Welt.
        foreach (var link in entry.Links)
        {
            if (link is PlayerLink player && !IsOwn(player.Name) && player.End <= text.Length)
                cuts.Add((player.Start, player.Length, Name(player.Name)));
        }

        // Namen im Text: erst die vollen, dann Vor- und Nachnamen.
        var names = pseudonyms.Keys.Select(name => (Text: name, Owner: (string?)name))
            .Concat(parts.Select(pair => (Text: pair.Key, Owner: pair.Value)))
            .OrderByDescending(item => item.Text.Length);

        foreach (var (name, owner) in names)
        {
            for (var at = text.IndexOf(name, StringComparison.Ordinal); at >= 0; at = text.IndexOf(name, at + 1, StringComparison.Ordinal))
            {
                if (NameInText.Match(text, at, name.Length) is not { } length)
                    continue;

                // Nicht mitten in Gegenstands- oder Webadressen-Links, sonst gingen sie verloren.
                var end = at + length;
                if (cuts.Any(cut => at < cut.Start + cut.Length && end > cut.Start)
                    || entry.Links.Any(link => link is not PlayerLink && at < link.End && end > link.Start))
                    continue;

                // Heißen mehrere so, ist offen, wer gemeint ist: dann nur "Person".
                var shown = owner is null ? word() : pseudonyms[owner];

                // "Arias Hut" wird zu "Person A's Hut"; ein bloßes s läse sich dort falsch.
                cuts.Add((at, length, length > name.Length ? $"{shown}'s" : shown));
            }
        }

        var sender = entry.SenderName.Length > 0 && ChatLinks.SenderOf(entry) is not null
            ? Name(entry.SenderName)
            : entry.SenderName;

        if (cuts.Count == 0)
            return entry with { SenderName = sender, SenderWorld = sender == entry.SenderName ? entry.SenderWorld : null };

        cuts.Sort((a, b) => a.Start.CompareTo(b.Start));
        var result = new StringBuilder(text.Length);
        var links = new List<ChatLink>();
        var position = 0;
        var shift = 0;

        foreach (var (start, length, with) in cuts)
        {
            result.Append(text, position, start - position).Append(with);
            position = start + length;
        }

        result.Append(text, position, text.Length - position);

        // Links mitnehmen: ersetzte Namen bekommen die neue Länge, alles dahinter rückt.
        foreach (var link in entry.Links)
        {
            shift = 0;
            ChatLink? moved = link;
            foreach (var (start, length, with) in cuts)
            {
                var end = start + length;
                if (start == link.Start && length == link.Length)
                {
                    moved = link with { Start = link.Start + shift, Length = with.Length };
                    break;
                }

                if (end <= link.Start)
                {
                    shift += with.Length - length;
                    continue;
                }

                if (start < link.End)
                {
                    // Ein Name mitten in einem anderen Link: der Link fällt weg.
                    moved = null;
                    break;
                }
            }

            if (moved is not null && moved.Start == link.Start && moved.Length == link.Length)
                moved = link with { Start = link.Start + shift };

            if (moved is not null)
                links.Add(moved);
        }

        return entry with
        {
            SenderName = sender,
            SenderWorld = sender == entry.SenderName ? entry.SenderWorld : null,
            Text = result.ToString(),
            Links = links,
        };
    }

    private sealed record Masked(int Version, bool ShowWorld, ChatEntry Entry);
}
