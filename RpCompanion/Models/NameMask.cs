using System.Runtime.CompilerServices;
using System.Text;

namespace RpCompanion.Models;

/// <summary>
/// Macht Namen für Screenshots unkenntlich, auch den eigenen. Jede Person bekommt für die
/// Sitzung einen festen Decknamen ("Person B"), damit Gespräche lesbar bleiben; "Person A"
/// ist immer man selbst. Ersetzt werden Absender, verlinkte Namen und Namen im Text. Nur die
/// Anzeige ändert sich, Aktionen wie Flüstern gehen weiter an die echte Person.
/// </summary>
public sealed class NameMask
{
    // Auch kurze Vornamen wie "Bo" verraten jemanden; gesucht wird nur mit großem Anfangsbuchstaben.
    private const int ShortestPart = 2;

    // Die eigene Nummer.
    private const int Own = 0;

    // Je Name seine Nummer, 0 ist man selbst. Das Wort davor kommt erst beim Anzeigen dazu und
    // wechselt so mit der Sprache.
    private readonly Dictionary<string, int> pseudonyms = new(StringComparer.Ordinal);

    // Vor- und Nachnamen, die im Text vorkommen können; null, wenn mehrere Personen so heißen.
    private readonly Dictionary<string, string?> parts = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<ChatEntry, Masked> cache = new();
    private readonly Func<string> word;

    // Was im Text zu suchen ist und wem es gehört, das Längste zuerst; gilt für diesen Stand.
    private (string Text, string? Owner)[] searched = [];
    private int searchedVersion = -1;

    private string? ownName;
    private int others;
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

    /// <summary>Das Wort vor dem Buchstaben, null bei sichtbaren Namen. Davon hängt ab, wie lang Zeilen sind.</summary>
    public string? Word => enabled ? word() : null;

    /// <summary>Der eigene Name; null, solange er unbekannt ist.</summary>
    public string? OwnName
    {
        get => ownName;
        set
        {
            if (ownName == value)
                return;

            var switched = ownName is not null;
            ownName = value;

            // Mit einem anderen Charakter fängt alles neu an, sonst hießen beide "Person A".
            if (switched)
                Clear();
            else
                KnowOwn();
        }
    }

    /// <summary>Beim Ausloggen: Decknamen neu vergeben.</summary>
    public void Clear()
    {
        pseudonyms.Clear();
        parts.Clear();
        others = 0;
        learnedFrom = null;
        KnowOwn();
    }

    public Dictionary<string, int> Keep() => new(pseudonyms);

    /// <summary>Nach einem Update: Alle behalten ihren Buchstaben.</summary>
    public void Restore(IReadOnlyDictionary<string, int> kept)
    {
        Clear();
        foreach (var (name, number) in kept)
        {
            if (!pseudonyms.TryAdd(name, number))
                continue;

            others = Math.Max(others, number);
            if (number != Own)
                KnowParts(name);
        }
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
        if (!enabled || name.Length == 0)
            return name;

        Know(name);
        return Shown(name);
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

        if (cache.TryGetValue(entry, out var known)
            && known.Version == version && known.ShowWorld == showWorld && known.Word == word())
        {
            return known.Entry;
        }

        // Alle Beteiligten kennen, bevor ersetzt wird: Wer seinen Namen selbst schreibt, stünde
        // sonst beim ersten Mal lesbar da.
        Know(entry);

        // Erst die Welten an die Links hängen, damit sie mit dem Namen verschwinden.
        var masked = Mask(ChatLinks.WithWorldNames(entry, showWorld));
        cache.AddOrUpdate(entry, new Masked(version, showWorld, word(), masked));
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
        if (name.Length == 0 || pseudonyms.ContainsKey(name))
            return;

        version++;
        if (IsOwn(name))
        {
            // Nur anders geschrieben, etwa "A. Wind"; die Teile sind längst bekannt.
            pseudonyms[name] = Own;
            return;
        }

        pseudonyms[name] = ++others;
        KnowParts(name);
    }

    private void KnowOwn()
    {
        version++;
        if (string.IsNullOrEmpty(ownName))
            return;

        // Vielleicht stand er schon im Verlauf, bevor klar war, wer man ist.
        foreach (var known in pseudonyms.Keys.Where(IsOwn).ToList())
            pseudonyms[known] = Own;

        pseudonyms[ownName] = Own;
        KnowParts(ownName);
    }

    private void KnowParts(string name)
    {
        foreach (var part in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Length >= ShortestPart)
                parts[part] = parts.TryGetValue(part, out var other) && other != name ? null : name;
        }
    }

    private string Shown(string name) => $"{word()} {Letters(pseudonyms[name])}";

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
            if (link is PlayerLink player && player.End <= text.Length)
                cuts.Add((player.Start, player.Length, Name(player.Name)));
        }

        // Namen im Text: erst die vollen, dann Vor- und Nachnamen.
        foreach (var (name, owner) in Searched())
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
                var shown = owner is null ? word() : Shown(owner);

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

        foreach (var (start, length, with) in cuts)
        {
            result.Append(text, position, start - position).Append(with);
            position = start + length;
        }

        result.Append(text, position, text.Length - position);

        foreach (var link in entry.Links)
        {
            if (Moved(link, cuts) is { } moved)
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

    /// <summary>
    /// Alle Namen und ihre Teile. Nur neu sortiert, wenn jemand dazugekommen ist: Unter vielen
    /// Leuten dauerte das je Nachricht sonst länger als das Ersetzen selbst.
    /// </summary>
    private (string Text, string? Owner)[] Searched()
    {
        if (searchedVersion != version)
        {
            searchedVersion = version;
            searched =
            [
                .. pseudonyms.Keys.Select(name => (Text: name, Owner: (string?)name))
                    .Concat(parts.Select(pair => (Text: pair.Key, Owner: pair.Value)))
                    .OrderByDescending(item => item.Text.Length),
            ];
        }

        return searched;
    }

    /// <summary>
    /// Der Link im Text mit den Decknamen: Ein ersetzter Name bekommt die neue Länge, alles
    /// dahinter rückt. Null, wenn mitten darin ein Name ersetzt wurde.
    /// </summary>
    /// <param name="cuts">Die ersetzten Stellen, nach Position geordnet.</param>
    private static ChatLink? Moved(ChatLink link, List<(int Start, int Length, string With)> cuts)
    {
        var shift = 0;
        foreach (var (start, length, with) in cuts)
        {
            if (start == link.Start && length == link.Length)
                return link with { Start = link.Start + shift, Length = with.Length };

            if (start + length <= link.Start)
                shift += with.Length - length;
            else if (start < link.End)
                return null;
        }

        return link with { Start = link.Start + shift };
    }

    private sealed record Masked(int Version, bool ShowWorld, string Word, ChatEntry Entry);
}
