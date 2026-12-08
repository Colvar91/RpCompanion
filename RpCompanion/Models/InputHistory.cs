namespace RpCompanion.Models;

/// <summary>
/// Gesendete Eingaben zum Zurückholen mit den Pfeiltasten. Der gerade getippte
/// Entwurf geht beim Blättern nicht verloren.
/// </summary>
public sealed class InputHistory(int capacity = 50)
{
    private readonly List<string> entries = [];
    private int position = -1; // -1 = es wird nicht geblättert
    private string draft = string.Empty;

    public void Add(string text)
    {
        position = -1;
        if (string.IsNullOrWhiteSpace(text))
            return;

        // Erneut Gesendetes rückt ans Ende, statt doppelt zu erscheinen.
        entries.Remove(text);
        entries.Add(text);

        if (entries.Count > capacity)
            entries.RemoveAt(0);
    }

    /// <returns>Die nächstältere Eingabe oder null, wenn es keine gibt.</returns>
    public string? Older(string current)
    {
        if (entries.Count == 0 || position == 0)
            return null;

        if (position < 0)
        {
            draft = current;
            position = entries.Count;
        }

        return entries[--position];
    }

    /// <returns>Die nächstjüngere Eingabe, am Ende den Entwurf, sonst null.</returns>
    public string? Newer()
    {
        if (position < 0)
            return null;

        if (++position < entries.Count)
            return entries[position];

        position = -1;
        return draft;
    }

    public void Clear()
    {
        entries.Clear();
        position = -1;
        draft = string.Empty;
    }
}
