using System.Text;

namespace RpCompanion.Models;

/// <summary>Ein zusammenhängendes, einfarbiges Stück an seiner Position.</summary>
/// <param name="Start">Wo es im ganzen Text beginnt, Zeilenwechsel mitgezählt.</param>
public readonly record struct TextRun(
    string Text, bool IsHighlighted, float X, int Line, int Link = 0, RpMark Mark = RpMark.None, int Start = 0)
{
    public int End => Start + Text.Length;
}

/// <summary>
/// Wortumbruch für Text mit wechselnden Farben, den ImGui selbst nicht kann.
/// Die Breitenmessung wird übergeben, damit die Logik ohne ImGui auskommt.
/// </summary>
public static class TextLayout
{
    public static IReadOnlyList<TextRun> Wrap(
        IReadOnlyList<TextSegment> segments,
        float maxWidth,
        Func<string, float> measure)
    {
        var runs = new List<TextRun>();
        var x = 0f;
        var line = 0;
        var at = 0;

        foreach (var part in Words(segments))
        {
            var word = part;
            var next = at + word.Sum(piece => piece.Text.Length);

            // Systemmeldungen können Zeilenumbrüche enthalten.
            var breaksLine = word[^1].Text.EndsWith('\n');
            if (breaksLine)
            {
                word[^1] = word[^1] with { Text = word[^1].Text.TrimEnd('\r', '\n') };
                if (word[^1].Text.Length == 0)
                    word.RemoveAt(word.Count - 1);
            }

            // Nachfolgende Leerzeichen dürfen über den Rand hinausragen.
            var visibleWidth = measure(string.Concat(word.Select(part => part.Text)).TrimEnd());

            if (x > 0 && x + visibleWidth > maxWidth)
                NewLine();

            foreach (var piece in word)
            {
                if (visibleWidth <= maxWidth)
                {
                    Place(piece.Text, piece.IsHighlighted, piece.Link, piece.Mark);
                    continue;
                }

                // Wort breiter als das Fenster: zeichenweise trennen.
                foreach (var rune in piece.Text.EnumerateRunes())
                {
                    var glyph = rune.ToString();
                    if (x > 0 && !Rune.IsWhiteSpace(rune) && x + measure(glyph) > maxWidth)
                        NewLine();

                    Place(glyph, piece.IsHighlighted, piece.Link, piece.Mark);
                }
            }

            // Auch der weggelassene Zeilenwechsel zählt mit.
            at = next;
            if (breaksLine)
                NewLine();
        }

        return runs;

        void NewLine()
        {
            x = 0;
            line++;
        }

        void Place(string text, bool isHighlighted, int link, RpMark mark)
        {
            // Gleiche Farbe in derselben Zeile zusammenfassen spart Zeichenaufrufe.
            if (runs.Count > 0 && runs[^1] is var last && last.Line == line
                && last.IsHighlighted == isHighlighted && last.Link == link && last.Mark == mark)
            {
                runs[^1] = last with { Text = last.Text + text };

                // Das Ganze messen: ImGui rundet jede Messung auf, einzeln
                // addiert entstünden vor dem nächsten Farbwechsel Lücken.
                x = last.X + measure(runs[^1].Text);
            }
            else
            {
                runs.Add(new TextRun(text, isHighlighted, x, line, link, mark, at));
                x += measure(text);
            }

            at += text.Length;
        }
    }

    /// <summary>Vor welchem Zeichen eine Stelle im umbrochenen Text liegt; daneben zählt das nächste.</summary>
    /// <param name="x">Abstand vom linken Rand des Textes.</param>
    /// <param name="line">Die Zeile, auch eine leere oder eine hinter dem Ende.</param>
    public static int IndexAt(IReadOnlyList<TextRun> runs, float x, int line, Func<string, float> measure)
    {
        // Das letzte Stück, das davor beginnt; links vom Text das erste der Zeile.
        TextRun? found = null;
        foreach (var run in runs)
        {
            if (run.Line > line || (run.Line == line && run.X > x && found?.Line == line))
                break;

            found = run;
        }

        if (found is not { } hit)
            return 0;

        // In einer leeren Zeile oder hinter dem Ende: gleich nach dem Text davor.
        if (hit.Line < line)
            return hit.End;

        var index = 0;
        var left = hit.X;
        foreach (var rune in hit.Text.EnumerateRunes())
        {
            var right = hit.X + measure(hit.Text[..(index + rune.Utf16SequenceLength)]);
            if (x < (left + right) / 2)
                break;

            index += rune.Utf16SequenceLength;
            left = right;
        }

        return hit.Start + index;
    }

    /// <summary>
    /// Zerlegt in Wörter samt folgendem Leerraum. Ein Wort kann aus mehreren
    /// Farbstücken bestehen, etwa bei <c>ruft"Halt!"</c>.
    /// </summary>
    private static IEnumerable<List<TextSegment>> Words(IReadOnlyList<TextSegment> segments)
    {
        var word = new List<TextSegment>();
        var afterSpace = false;
        var afterBreak = false;

        foreach (var segment in segments)
        {
            var start = 0;
            for (var i = 0; i < segment.Text.Length; i++)
            {
                var isSpace = segment.Text[i] == ' ';
                if (afterBreak || (afterSpace && !isSpace))
                {
                    if (i > start)
                        word.Add(segment with { Text = segment.Text[start..i] });

                    if (word.Count > 0)
                        yield return word;

                    word = [];
                    start = i;
                }

                afterSpace = isSpace;
                afterBreak = segment.Text[i] == '\n';
            }

            if (segment.Text.Length > start)
                word.Add(segment with { Text = segment.Text[start..] });
        }

        if (word.Count > 0)
            yield return word;
    }
}
