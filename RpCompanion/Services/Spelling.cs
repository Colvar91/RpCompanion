using System.Collections.Concurrent;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Die Rechtschreibhilfe des Legasthenie-Modus. Das Wörterbuch lädt erst, wenn sie an ist, und
/// im Hintergrund. Richtig sind auch Namen aus dem Chat, Begriffe aus dem Spiel und was man
/// sich selbst gemerkt hat.
/// </summary>
/// <param name="path">Die Datei mit dem Wörterbuch.</param>
/// <param name="ownName">Der Name des eigenen Charakters, null vor dem Einloggen.</param>
public sealed class Spelling(
    Configuration configuration,
    Action saveConfiguration,
    string path,
    Func<PhraseBook> phrases,
    Func<string?> ownName,
    IPluginLog log)
{
    // Aus dem Chat kommt es womöglich in einem anderen Thread als das Zeichnen.
    private readonly ConcurrentDictionary<string, bool> heard = new(StringComparer.OrdinalIgnoreCase);
    private volatile bool heardSomeone;

    private Task<GermanWords?>? loading;
    private SpellChecker? checker;
    private HashSet<string> accepted = new(StringComparer.OrdinalIgnoreCase);
    private (string OwnWords, string Names, PhraseBook Phrases)? acceptedFrom;

    /// <summary>Null, solange sie aus ist oder noch lädt. In jedem Bild neu fragen.</summary>
    public SpellChecker? Checker
    {
        get
        {
            if (!configuration.ChecksSpelling())
            {
                loading = null;
                checker = null;
                return null;
            }

            loading ??= Task.Run(Load);
            if (!loading.IsCompleted || loading.Result is not { } words)
                return null;

            checker ??= new SpellChecker(words, word => accepted.Contains(word) || heard.ContainsKey(word), Learn);
            Refresh(checker);
            return checker;
        }
    }

    /// <summary>Eine Nachricht ist da: Wer im Chat ist, dessen Name ist kein Fehler.</summary>
    public void Hear(ChatEntry entry)
    {
        foreach (var name in entry.Links.OfType<PlayerLink>().Select(link => link.Name).Append(entry.SenderName))
        {
            foreach (var part in PartsOf(name))
                heardSomeone |= heard.TryAdd(part, true);
        }
    }

    /// <summary>Beim Ausloggen, wie alles aus dem Chat.</summary>
    public void Clear()
    {
        heard.Clear();
        heardSomeone = true;
    }

    private void Refresh(SpellChecker current)
    {
        if (heardSomeone)
        {
            heardSomeone = false;
            current.Forget();
        }

        var names = $"{ownName()} {configuration.MentionWords}";
        if (acceptedFrom is { } from && from.OwnWords == configuration.OwnWords && from.Names == names && from.Phrases == phrases())
            return;

        acceptedFrom = (configuration.OwnWords, names, phrases());
        accepted = new HashSet<string>(PartsOf(configuration.OwnWords).Concat(PartsOf(names)), StringComparer.OrdinalIgnoreCase);

        // Nur Namen von Orten, Jobs und Gegnern: Die übrigen Wörter kennt das Wörterbuch, und aus
        // einem englischen Spiel kämen sonst lauter englische dazu.
        foreach (var word in phrases().Categories.SelectMany(category => category.Phrases)
                     .Where(phrase => !phrase.IsSentence).SelectMany(phrase => PartsOf(phrase.Text)))
        {
            if (char.IsUpper(word[0]))
                accepted.Add(word);
        }

        current.Forget();
    }

    private void Learn(string word)
    {
        configuration.OwnWords = configuration.OwnWords.Trim(' ', ',') is { Length: > 0 } before ? $"{before}, {word}" : word;
        saveConfiguration();
    }

    private GermanWords? Load()
    {
        try
        {
            var words = new GermanWords(File.ReadAllBytes(path));

            // Einmal benutzt, ruckelt auch der erste Vorschlag nicht.
            new SpellChecker(words, _ => false).Suggest("fileicht", 1);
            log.Debug($"Wörterbuch geladen: {words.Count} Wörter.");
            return words;
        }
        catch (Exception ex)
        {
            log.Error(ex, "Das Wörterbuch konnte nicht geladen werden, die Rechtschreibhilfe bleibt aus.");
            return null;
        }
    }

    // Geprüft wird mit geradem Apostroph, gemerkt wie geschrieben: "Krumbolt’s".
    private static IEnumerable<string> PartsOf(string text) =>
        text.Replace('’', '\'').Split([' ', ',', '-', '(', ')', '„', '“', '"', '.', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part.Length > 1);
}
