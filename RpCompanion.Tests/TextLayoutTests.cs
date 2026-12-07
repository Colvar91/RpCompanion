using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Zeilenumbruch für farbigen Text.</summary>
public static class TextLayoutTests
{
    public static void Run()
    {
        // Jedes Zeichen ist 1 breit; "/" trennt die Zeilen.
        static string Wrap(string text, float width) => string.Join(
            "/",
            TextLayout.Wrap(HighlightSegmenter.Speech(text), width, t => t.Length)
                .GroupBy(run => run.Line)
                .Select(line => string.Concat(line.Select(run => run.Text))));

        Check.Equal("Umbruch: Wörter", Wrap("eins zwei drei", 9), "eins zwei /drei");
        Check.Equal("Umbruch: Farbwechsel im Wort", Wrap("abc ruft\"Ja\" x", 9), "abc /ruft\"Ja\" /x");
        Check.Equal("Umbruch: langes Wort", Wrap("abcdefgh", 3), "abc/def/gh");

        // ImGui rundet Breiten auf: Beim Zusammenfassen darf sich das nicht addieren.
        var runs = TextLayout.Wrap(
            HighlightSegmenter.Speech("Aria Wind sagt dazu sehr leise \"Ja\""),
            500,
            t => MathF.Ceiling(t.Length * 6.4f));
        Check.Equal("Umbruch: keine Lücke durch Runden", runs[1].X, MathF.Ceiling(runs[0].Text.Length * 6.4f));

        RandomTexts();
    }

    private static void RandomTexts()
    {
        var random = new Random(1);
        const string alphabet = "ab c  \"„“x";

        for (var n = 0; n < 2000; n++)
        {
            var text = new string(Enumerable.Range(0, random.Next(0, 60))
                .Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
            var width = random.Next(1, 20);
            var runs = TextLayout.Wrap(HighlightSegmenter.Speech(text), width, t => t.Length);

            Check.Equal("Umbruch: kein Zeichen verloren", string.Concat(runs.Select(run => run.Text)), text);

            foreach (var line in runs.GroupBy(run => run.Line))
            {
                var x = 0f;
                foreach (var run in line)
                {
                    Check.Equal($"Umbruch: Position in '{text}'", run.X, x);
                    x += run.Text.Length;
                }

                var visible = string.Concat(line.Select(run => run.Text)).TrimEnd().Length;
                Check.True($"Umbruch: Breite {width} für '{text}'", visible <= width);
            }
        }
    }
}
