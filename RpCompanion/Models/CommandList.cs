namespace RpCompanion.Models;

/// <summary>Ein Befehl des Spiels oder eines Plugins.</summary>
/// <param name="Names">Alle Schreibweisen mit Schrägstrich, die gebräuchlichste zuerst.</param>
/// <param name="Description">Erklärung, beim Spiel in dessen Sprache.</param>
public sealed record CommandEntry(IReadOnlyList<string> Names, string Description)
{
    /// <summary>
    /// Ein Satz für die Liste. Das Spiel schreibt zuerst alle Namen und die Verwendung, die
    /// eigentliche Erklärung folgt nach einem Pfeil.
    /// </summary>
    public string Summary()
    {
        var arrow = Description.IndexOf('→');
        var text = (arrow < 0 ? Description : Description[(arrow + 1)..]).Trim();
        var end = text.IndexOf('\n');
        if (end >= 0)
            text = text[..end];

        var stop = text.IndexOf(". ", StringComparison.Ordinal);
        return (stop > 0 ? text[..stop] : text).TrimEnd('.', '\r', ' ');
    }

    /// <summary>Die ganze Erklärung ohne die Zeile, die nur die Namen aufzählt.</summary>
    public string Details()
    {
        var text = Description.Replace("\r", string.Empty).Trim();
        var end = text.IndexOf('\n');
        return end > 0 && text.StartsWith('/') ? text[(end + 1)..].Trim() : text;
    }
}

/// <summary>Sucht Befehle zu dem, was schon getippt ist.</summary>
public sealed class CommandList(IReadOnlyList<CommandEntry> commands)
{
    public static readonly CommandList Empty = new([]);

    /// <returns>Der Befehl und die Schreibweise, die zum Getippten passt.</returns>
    public IReadOnlyList<(CommandEntry Entry, string Name)> Find(string prefix, int limit) =>
    [
        .. commands
            .Select(entry => (Entry: entry, Name: entry.Names.FirstOrDefault(
                name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))))
            .Where(match => match.Name is not null)
            .Select(match => (match.Entry, Name: match.Name!))
            .OrderBy(match => match.Entry.Names.Contains(prefix, StringComparer.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(match => MessageSplitter.IsChatCommand(match.Name) ? 0 : 1)
            .ThenBy(match => match.Name, StringComparer.OrdinalIgnoreCase)
            .DistinctBy(match => match.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit),
    ];

    public CommandEntry? Exact(string name) =>
        commands.FirstOrDefault(entry => entry.Names.Contains(name, StringComparer.OrdinalIgnoreCase));
}
