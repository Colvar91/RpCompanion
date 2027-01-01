namespace RpCompanion.Models;

/// <summary>
/// Gesendete Eingaben zum Zurückholen mit den Pfeiltasten. Der gerade getippte Entwurf geht
/// beim Blättern nicht verloren. Jedes Flüstergespräch hat seinen eigenen Verlauf, alle anderen
/// Tabs teilen sich einen: Sonst holte man Privates in einen öffentlichen Kanal zurück.
/// </summary>
/// <param name="capacity">So viele Eingaben bleiben je Verlauf.</param>
public sealed class InputHistory(int capacity = 50)
{
    private readonly Dictionary<string, Sent> places = [];

    /// <param name="place">Das Gespräch, "" für alle anderen Tabs.</param>
    public void Add(string text, string place = "")
    {
        if (!places.TryGetValue(place, out var sent))
            places[place] = sent = new Sent();

        sent.Position = -1;
        if (string.IsNullOrWhiteSpace(text))
            return;

        // Erneut Gesendetes rückt ans Ende, statt doppelt zu erscheinen.
        sent.Entries.Remove(text);
        sent.Entries.Add(text);

        if (sent.Entries.Count > capacity)
            sent.Entries.RemoveAt(0);
    }

    /// <returns>Die nächstältere Eingabe oder null, wenn es keine gibt.</returns>
    public string? Older(string current, string place = "")
    {
        if (!places.TryGetValue(place, out var sent) || sent.Entries.Count == 0 || sent.Position == 0)
            return null;

        if (sent.Position < 0)
        {
            sent.Draft = current;
            sent.Position = sent.Entries.Count;
        }

        return sent.Entries[--sent.Position];
    }

    /// <returns>Die nächstjüngere Eingabe, am Ende den Entwurf, sonst null.</returns>
    public string? Newer(string place = "")
    {
        if (!places.TryGetValue(place, out var sent) || sent.Position < 0)
            return null;

        if (++sent.Position < sent.Entries.Count)
            return sent.Entries[sent.Position];

        sent.Position = -1;
        return sent.Draft;
    }

    /// <summary>Ein Gespräch heißt jetzt anders, etwa weil die Welt der Person bekannt wurde.</summary>
    public void Rename(string from, string to)
    {
        if (from == to || !places.Remove(from, out var moved))
            return;

        // Was unter dem neuen Namen schon da ist, ist das Jüngere.
        if (places.TryGetValue(to, out var known))
        {
            foreach (var text in known.Entries)
            {
                moved.Entries.Remove(text);
                moved.Entries.Add(text);
            }

            moved.Entries.RemoveRange(0, Math.Max(0, moved.Entries.Count - capacity));
            moved.Position = -1;
        }

        places[to] = moved;
    }

    public void Clear() => places.Clear();

    public Dictionary<string, List<string>> Keep() =>
        places.ToDictionary(place => place.Key, place => place.Value.Entries.ToList());

    /// <summary>Nach einem Update; was inzwischen gesendet wurde, bleibt das Jüngste.</summary>
    public void Restore(IReadOnlyDictionary<string, List<string>> kept)
    {
        foreach (var (place, earlier) in kept)
        {
            var later = places.TryGetValue(place, out var sent) ? sent.Entries.ToList() : [];
            foreach (var text in earlier.Concat(later))
                Add(text, place);
        }
    }

    private sealed class Sent
    {
        public List<string> Entries { get; } = [];

        /// <summary>-1, solange nicht geblättert wird.</summary>
        public int Position { get; set; } = -1;

        public string Draft { get; set; } = string.Empty;
    }
}
