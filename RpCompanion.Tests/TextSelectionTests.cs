using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Text im Verlauf markieren und kopieren.</summary>
public static class TextSelectionTests
{
    public static void Run()
    {
        Copying();
        Words();
        Hitting();
        RandomHits();
    }

    private static void Copying()
    {
        ChatEntry Line(long id, string text) =>
            new(id, new DateTime(2027, 1, 1), XivChatType.Say, "Aria", null, text);

        ChatEntry[] entries = [Line(3, "eins zwei"), Line(5, "drei"), Line(9, "vier fünf")];
        var selection = new TextSelection();
        string Copy() => selection.TextIn(entries, entry => entry.Text);

        Check.True("Markieren: anfangs nichts", selection.IsEmpty);
        Check.Equal("Markieren: nichts kopiert nichts", Copy(), string.Empty);

        selection.Select(new TextPosition(3, 5), new TextPosition(3, 5));
        Check.True("Markieren: ein Klick ist noch keine Markierung", selection.IsEmpty);

        selection.Extend(new TextPosition(3, 9));
        Check.Equal("Markieren: in einer Nachricht", Copy(), "zwei");

        selection.Extend(new TextPosition(3, 0));
        Check.Equal("Markieren: rückwärts", Copy(), "eins ");

        selection.Select(new TextPosition(3, 5), new TextPosition(9, 4));
        Check.Equal("Markieren: über mehrere Nachrichten", Copy(), "zwei\r\ndrei\r\nvier");

        selection.Select(new TextPosition(9, 4), new TextPosition(3, 5));
        Check.Equal("Markieren: von unten nach oben", Copy(), "zwei\r\ndrei\r\nvier");
        Check.Equal("Markieren: Bereich in der Mitte", selection.RangeIn(5, 4), (0, 4));
        Check.Equal("Markieren: außerhalb", selection.RangeIn(10, 4), (0, 0));

        // Begann das Ziehen hinter dem letzten Zeichen, soll keine leere Zeile davorstehen.
        selection.Select(new TextPosition(3, 9), new TextPosition(5, 4));
        Check.Equal("Markieren: ohne leere Zeile", Copy(), "drei");

        // Oben fällt eine Nachricht weg, unten wächst der Block weiter.
        selection.Select(new TextPosition(3, 0), new TextPosition(9, 9));
        entries = [Line(5, "drei"), Line(9, "vier fünf sechs")];
        Check.Equal("Markieren: Verlauf ändert sich", Copy(), "drei\r\nvier fünf");

        entries = [Line(5, "drei"), Line(9, "vier")];
        Check.Equal("Markieren: Text wird kürzer", Copy(), "drei\r\nvier");

        entries = [Line(5, "a\nb")];
        Check.Equal("Markieren: Zeilenwechsel in der Nachricht", Copy(), "a\r\nb");

        selection.Clear();
        Check.True("Markieren: aufgehoben", selection.IsEmpty);
        Check.Equal("Markieren: danach nichts", Copy(), string.Empty);
    }

    private static void Words()
    {
        static string Word(string text, int index)
        {
            var (start, end) = TextSelection.WordAt(text, index);
            return text[start..end];
        }

        Check.Equal("Wort: mitten darin", Word("Aria: geht's gut?", 8), "geht's");
        Check.Equal("Wort: am Anfang", Word("Aria: hallo", 0), "Aria");
        Check.Equal("Wort: am Ende", Word("Aria: hallo", 11), "hallo");
        Check.Equal("Wort: Umlaute", Word("über Öl", 6), "Öl");
        Check.Equal("Wort: keins", Word("a -- b", 3), string.Empty);
        Check.Equal("Wort: leerer Text", Word(string.Empty, 0), string.Empty);
    }

    private static void Hitting()
    {
        // Jedes Zeichen ist 10 breit: "eins zwei " und "drei" stehen untereinander.
        static float Measure(string text) => text.Length * 10;
        var runs = TextLayout.Wrap([new TextSegment("eins zwei drei", false)], 100, Measure);
        int At(float x, int line) => TextLayout.IndexAt(runs, x, line, Measure);

        Check.Equal("Treffer: links daneben", At(-50, 0), 0);
        Check.Equal("Treffer: linke Hälfte des Zeichens", At(14, 0), 1);
        Check.Equal("Treffer: rechte Hälfte des Zeichens", At(16, 0), 2);
        Check.Equal("Treffer: zweite Zeile", At(0, 1), 10);
        Check.Equal("Treffer: rechts daneben", At(500, 1), 14);
        Check.Equal("Treffer: unter dem Text", At(0, 7), 14);
        Check.Equal("Treffer: kein Text", TextLayout.IndexAt([], 5, 0, Measure), 0);

        // Der Zeilenwechsel selbst steht in keinem Stück, zählt aber als Zeichen.
        var broken = TextLayout.Wrap([new TextSegment("ab\r\n\ncd", false)], 100, Measure);
        Check.Equal("Treffer: nach Zeilenwechseln", broken[^1].Start, 5);
        Check.Equal("Treffer: leere Zeile", TextLayout.IndexAt(broken, 30, 1, Measure), 2);

        // Zwei Hälften eines Emojis bleiben zusammen.
        var emoji = TextLayout.Wrap([new TextSegment("a😀b", false)], 100, Measure);
        for (var x = 0; x < 50; x++)
            Check.True("Treffer: Emoji nicht geteilt", TextLayout.IndexAt(emoji, x, 0, Measure) != 2);
    }

    private static void RandomHits()
    {
        static float Measure(string text) => text.Length * 10;
        var random = new Random(7);
        const string alphabet = "ab c  \"„“x\n";

        for (var n = 0; n < 2000; n++)
        {
            var text = new string(Enumerable.Range(0, random.Next(1, 60))
                .Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
            var runs = TextLayout.Wrap(HighlightSegmenter.Speech(text), random.Next(1, 20) * 10, Measure);

            foreach (var run in runs)
            {
                Check.Equal($"Treffer: Anfang in '{text}'", text[run.Start..run.End], run.Text);

                // Knapp rechts neben der Kante vor einem Zeichen liegt man vor genau diesem.
                for (var i = 0; i < run.Text.Length; i++)
                    Check.Equal($"Treffer: {i} in '{text}'", TextLayout.IndexAt(runs, run.X + i * 10 + 1, run.Line, Measure), run.Start + i);
            }
        }
    }
}
