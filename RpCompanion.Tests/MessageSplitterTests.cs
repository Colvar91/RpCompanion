using System.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Aufteilen langer Nachrichten.</summary>
public static class MessageSplitterTests
{
    private static readonly string LongText = string.Join(' ', Enumerable.Repeat("wort", 200));

    public static void Run()
    {
        Limits();
        Commands();
        RandomTexts();
    }

    private static void Limits()
    {
        Check.Equal("Teilen: kurz unverändert", MessageSplitter.Split("hallo").Parts.Single().Message, "hallo");
        Check.Equal("Teilen: 255 passt", MessageSplitter.Split("/s " + new string('a', 255)).Parts.Count, 1);
        Check.Equal("Teilen: 256 wird geteilt", MessageSplitter.Split("/s " + new string('a', 256)).Parts.Count, 2);
        Check.Equal("Teilen: 10000 erlaubt", MessageSplitter.Split(new string('a', 10000)).Error, null);
        Check.True("Teilen: 10001 abgelehnt", MessageSplitter.Split(new string('a', 10001)).Error is not null);
    }

    private static void Commands()
    {
        Check.Equal("Befehl: kurz bleibt", MessageSplitter.Split("/xlplugins").Parts.Single().Message, "/xlplugins");
        Check.True("Befehl: fremder lang abgelehnt", MessageSplitter.Split("/xyz " + LongText).Error is not null);
        Check.True("Befehl: /r lang abgelehnt", MessageSplitter.Split("/r " + LongText).Error is not null);
        Check.True("Befehl: /t <t> lang abgelehnt", MessageSplitter.Split("/t <t> " + LongText).Error is not null);
        Check.True(
            "Befehl: Flüsterziel in jedem Teil",
            MessageSplitter.Split("/t Bo Berg@Odin " + LongText).Parts
                .All(part => part.Message.StartsWith("/t Bo Berg@Odin ", StringComparison.Ordinal)));

        var body = "lehnt sich an. \"" + LongText + "\" Dann geht es weiter.";
        var split = MessageSplitter.Split("/em " + body);
        Check.Equal(
            "Befehl: keine Zusatzzeichen",
            string.Join(' ', split.Parts.Select(part => part.Message[4..])),
            body);
    }

    private static void RandomTexts()
    {
        var random = new Random(3);
        string[] words =
        [
            "a", "bb", "Straße", "über", "\"Hallo", "du\"", "*nickt", "leise*", "<seufzt>", "🎲🎲",
            new('x', 90), new('ä', 300),
        ];
        string[] prefixes = ["", "/s ", "/em ", "/cwl3 ", "/tell Aria Wind@Shiva "];

        for (var n = 0; n < 2000; n++)
        {
            var prefix = prefixes[random.Next(prefixes.Length)];
            var text = string.Join(' ', Enumerable.Range(0, random.Next(1, 120))
                .Select(_ => words[random.Next(words.Length)]));
            if (prefix.Length + text.Length > MessageSplitter.MaxInputChars)
                continue;

            var result = MessageSplitter.Split(prefix + text);
            Check.Equal("Zufall: kein Fehler", result.Error, null);

            foreach (var part in result.Parts)
            {
                Check.True("Zufall: nur Befehl und Text", part.Message == prefix + part.Source);
                Check.True("Zufall: höchstens 255 Zeichen", part.Source.Length <= MessageSplitter.PartChars);
                Check.True("Zufall: höchstens 500 Byte", Encoding.UTF8.GetByteCount(part.Message) <= MessageSplitter.MaxBytes);
                Check.True(
                    "Zufall: kein Zeichenpaar zerteilt",
                    part.Source.Length == 0
                    || (!char.IsLowSurrogate(part.Source[0]) && !char.IsHighSurrogate(part.Source[^1])));
            }

            Check.Equal(
                "Zufall: Text unverändert",
                string.Concat(result.Parts.Select(part => part.Source)).Replace(" ", ""),
                text.Replace(" ", ""));
        }
    }
}
