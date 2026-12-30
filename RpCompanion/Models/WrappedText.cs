namespace RpCompanion.Models;

/// <summary>
/// Zeilenumbruch für mehrzeilige Felder, die selbst nicht umbrechen können. Wie bei
/// <see cref="SoftWrap"/> werden Leerzeichen zu Zeilenwechseln, damit Länge und Cursor gleich
/// bleiben; hier darf man aber auch selbst Absätze machen. Welche Zeilenwechsel nur vom
/// Umbruch stammen, merkt sich diese Klasse.
/// </summary>
public sealed class WrappedText
{
    private readonly HashSet<int> wraps = [];

    /// <summary>Der Text mit allen Zeilenwechseln, wie er im Feld steht.</summary>
    public string Shown { get; private set; } = string.Empty;

    /// <summary>Der Text, wie er gemeint ist: nur mit den selbst gemachten Absätzen.</summary>
    public string Plain
    {
        get
        {
            if (wraps.Count == 0)
                return Shown;

            var letters = Shown.ToCharArray();
            foreach (var at in wraps)
                letters[at] = ' ';

            return new string(letters);
        }
    }

    public void Set(string plain)
    {
        Shown = plain.ReplaceLineEndings("\n");
        wraps.Clear();
    }

    /// <summary>
    /// Der Text nach einer Eingabe. Was davor und dahinter gleich blieb, behält seine Umbrüche;
    /// Zeilenwechsel dazwischen sind getippt oder eingefügt.
    /// </summary>
    public void Edit(string shown)
    {
        if (shown == Shown)
            return;

        var shorter = Math.Min(shown.Length, Shown.Length);
        var before = 0;
        while (before < shorter && shown[before] == Shown[before])
            before++;

        var after = 0;
        while (after < shorter - before && shown[^(after + 1)] == Shown[^(after + 1)])
            after++;

        var moved = shown.Length - Shown.Length;
        var kept = wraps
            .Where(at => at < before || at >= Shown.Length - after)
            .Select(at => at < before ? at : at + moved)
            .ToList();
        wraps.Clear();
        wraps.UnionWith(kept);
        Shown = shown;
    }

    /// <summary>Bricht neu um.</summary>
    /// <returns>Wahr, wenn sich <see cref="Shown"/> geändert hat; die Länge bleibt immer gleich.</returns>
    public bool Wrap(float width, Func<string, float> measure)
    {
        var letters = Plain.ToCharArray();
        var space = measure(" ");
        var x = 0f;
        wraps.Clear();

        for (var start = 0; start <= letters.Length;)
        {
            var end = Array.FindIndex(letters, start, letter => letter is ' ' or '\n');
            if (end < 0)
                end = letters.Length;

            var word = end > start ? measure(new string(letters, start, end - start)) : 0f;
            if (start == 0 || letters[start - 1] == '\n')
            {
                x = word;
            }
            else if (x > 0 && x + space + word > width)
            {
                wraps.Add(start - 1);
                x = word;
            }
            else
            {
                x += space + word;
            }

            start = end + 1;
        }

        foreach (var at in wraps)
            letters[at] = '\n';

        var shown = new string(letters);
        if (shown == Shown)
            return false;

        Shown = shown;
        return true;
    }
}
