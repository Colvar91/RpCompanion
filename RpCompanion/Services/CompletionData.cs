using System.Globalization;
using Dalamud.Plugin.Services;
using Lumina.Data.Structs.Excel;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Liest das Übersetzungswörterbuch und die Textbefehle aus den Spieldaten, in der Sprache des
/// Spiels: In ihr versteht es die Befehle, und in ihr liest man selbst die Begriffe.
/// </summary>
public sealed class CompletionData(
    IDataManager data, ICommandManager commands, ISeStringEvaluator evaluator, IPluginLog log)
{
    private volatile PhraseBook phrases = PhraseBook.Empty;
    private volatile IReadOnlyList<CommandEntry> gameCommands = [];

    /// <summary>Leer, bis im Hintergrund alles gelesen ist.</summary>
    public PhraseBook Phrases => phrases;

    /// <summary>Liest einmal im Hintergrund, damit weder Start noch Zeichnen warten.</summary>
    public void Preload() => _ = Task.Run(() =>
    {
        try
        {
            gameCommands = ReadCommands(out var localNames);
            MessageSplitter.LocalNames = localNames;
            phrases = new PhraseBook(ReadPhrases());
            log.Debug($"{phrases.Count} übersetzbare Begriffe und {gameCommands.Count} Befehle gelesen.");
        }
        catch (Exception ex)
        {
            log.Error(ex, "Befehle und Wörterbuch konnten nicht gelesen werden.");
        }
    });

    /// <summary>Jedes Eingabefeld braucht seine eigene Ergänzung.</summary>
    public InputCompletion CreateCompletion(Func<bool> showCommands, Func<SpellChecker?> spelling) =>
        new(() => phrases, FindCommands, ExplainCommand, showCommands, spelling);

    private IReadOnlyList<Suggestion> FindCommands(string prefix) =>
        [.. AllCommands().Find(prefix, InputCompletion.Limit).Select(match => Describe(match.Entry, match.Name))];

    private Suggestion? ExplainCommand(string name) =>
        AllCommands().Exact(name) is { } entry ? Describe(entry, name) : null;

    private static Suggestion Describe(CommandEntry entry, string name) =>
        new(name, name, entry.Summary(), entry.Details());

    // Plugins kommen und gehen, deshalb jedes Mal frisch. Gefragt wird nur beim Tippen.
    private CommandList AllCommands() => new(
    [
        .. gameCommands,
        .. commands.Commands
            .Where(command => command.Value.ShowInHelp)
            .Select(command => new CommandEntry([command.Key], command.Value.HelpMessage)),
    ]);

    private List<CommandEntry> ReadCommands(out Dictionary<string, string> localNames)
    {
        localNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<CommandEntry>();
        foreach (var row in data.GetExcelSheet<TextCommand>())
        {
            // Die Schreibweise in der eigenen Sprache zuerst, dann die englische.
            List<string> names =
            [
                .. new[] { row.Alias, row.Command, row.ShortAlias, row.ShortCommand }
                    .Select(name => name.ExtractText().Trim())
                    .Where(name => name.Length > 1 && name.StartsWith('/'))
                    .Distinct(StringComparer.OrdinalIgnoreCase),
            ];

            if (names.Count == 0)
                continue;

            result.Add(new CommandEntry(names, row.Description.ExtractText()));
            foreach (var name in names)
                localNames.TryAdd(name, row.Command.ExtractText().Trim().ToLowerInvariant());
        }

        return result;
    }

    private List<Phrase> ReadPhrases()
    {
        var result = new List<Phrase>();
        var rows = data.GetExcelSheet<Completion>().Where(row => row.Group > 0).ToList();

        // Die Überschrift einer Gruppe steht in 【Klammern】 und ist selbst kein Begriff.
        var categories = rows
            .Where(row => row.LookupTable.ExtractText().Length > 0)
            .GroupBy(row => row.Group)
            .ToDictionary(group => group.Key, group => group.First().Text.ExtractText().Trim('【', '】', ' '));

        foreach (var row in rows)
        {
            var table = row.LookupTable.ExtractText();
            var category = categories.GetValueOrDefault(row.Group, string.Empty);
            if (table is "@")
                continue;

            if (table.Length > 0)
            {
                result.AddRange(ReadTable(row.Group, table, category));
                continue;
            }

            var text = row.Text.ExtractText().Trim();
            if (text.Length > 0)
                result.Add(new Phrase(row.Group, row.RowId, text, category, row.GroupTitle.ExtractText().Trim('.', '-', ' ')));
        }

        return result;
    }

    /// <summary>
    /// Eine Gruppe, die auf eine andere Tabelle zeigt, etwa "Weather[col-1,1-20,22-23]": Orte,
    /// Jobs, Kommandos. Was keine Zahl ist, beschreibt nur die Spalte; es ist immer die erste mit Text.
    /// </summary>
    private List<Phrase> ReadTable(uint group, string table, string category)
    {
        var bracket = table.IndexOf('[');
        var name = bracket < 0 ? table : table[..bracket];
        var ranges = bracket < 0 ? [] : table[(bracket + 1)..].TrimEnd(']').Split(',').Select(Range).OfType<(uint, uint)>().ToList();

        // Textbefehle ergänzt schon die Befehlsliste.
        if (name == nameof(TextCommand))
            return [];

        try
        {
            var sheet = data.GetExcelSheet<RawRow>(name: name);
            var column = -1;
            for (var i = 0; i < sheet.Columns.Count && column < 0; i++)
            {
                if (sheet.Columns[i].Type == ExcelColumnDataType.String)
                    column = i;
            }

            if (column < 0)
                return [];

            return
            [
                .. sheet
                    .Where(row => ranges.Count == 0 || ranges.Any(range => row.RowId >= range.Item1 && row.RowId <= range.Item2))
                    .Select(row => (row.RowId, Text: row.ReadStringColumn(column).ExtractText().Trim()))
                    .Select(entry => entry with { Text = HasInflection(entry.Text) ? Inflect(group, entry.RowId) : entry.Text })
                    .Where(entry => entry.Text.Length > 0 && !HasInflection(entry.Text))
                    .Select(entry => new Phrase(group, entry.RowId, entry.Text, category)),
            ];
        }
        catch (Exception ex)
        {
            // Eine unbekannte Tabelle nach einem Spiel-Update soll die übrigen nicht mitreißen.
            log.Warning(ex, $"Begriffe aus {name} konnten nicht gelesen werden.");
            return [];
        }

        // Im Deutschen stehen dort Platzhalter für die Endung, etwa "schwarz[a] Coeurl".
        static bool HasInflection(string text) => text.Contains('[');

        static (uint, uint)? Range(string part)
        {
            var ends = part.Trim().Split('-');
            return uint.TryParse(ends[0], NumberStyles.None, CultureInfo.InvariantCulture, out var from)
                && uint.TryParse(ends[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var to)
                    ? (from, to)
                    : null;
        }
    }

    /// <summary>Der Name, wie ihn das Spiel im Chat zusammensetzt, etwa "Schwarzer Coeurl".</summary>
    private string Inflect(uint group, uint key)
    {
        try
        {
            return evaluator.EvaluateMacroString($"<fixed({group - 1},{key})>", language: data.Language).ExtractText().Trim();
        }
        catch (Exception ex)
        {
            // Dann fehlt nur dieser eine Name.
            log.Debug(ex, $"Begriff {group}/{key} konnte nicht zusammengesetzt werden.");
            return string.Empty;
        }
    }
}
