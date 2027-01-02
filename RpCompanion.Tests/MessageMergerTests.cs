using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Zusammensetzen geteilter Nachrichten im Verlauf.</summary>
public static class MessageMergerTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 20, 0, 0);
    private static readonly string FullPart = new('a', 250);

    /// <summary>Bildet nach, wie der Verlaufsdienst Nachrichten einreiht.</summary>
    private sealed class Log
    {
        private long lastId;

        public List<ChatEntry> Entries { get; } = [];

        public Log Receive(XivChatType type, string sender, string text, double second, bool own = false)
        {
            var next = new ChatEntry(++lastId, Start.AddSeconds(second), type, sender, null, text) { IsOwn = own };
            var continued = MessageMerger.FindContinued(Entries, next);
            if (continued >= 0)
                Entries[continued] = MessageMerger.Merge(Entries[continued], next);
            else
                Entries.Add(next);

            return this;
        }
    }

    public static void Run()
    {
        SplitMessageBecomesOneBlock();
        LongLinksStayInOneBlock();
        ClockMayJump();

        static int Count(XivChatType type, string sender, string text, double second) => new Log()
            .Receive(XivChatType.Say, "A", FullPart, 0)
            .Receive(type, sender, text, second)
            .Entries.Count;

        Check.Equal("Block: nach Pause getrennt", Count(XivChatType.Say, "A", "ende", 7), 2);
        Check.Equal("Block: anderer Kanal getrennt", Count(XivChatType.Party, "A", "ende", 1), 2);
        Check.Equal("Block: anderer Absender getrennt", Count(XivChatType.Say, "B", "ende", 1), 2);

        var shortMessages = new Log()
            .Receive(XivChatType.Say, "A", "kurz", 0)
            .Receive(XivChatType.Say, "A", "noch was", 1);
        Check.Equal("Block: kurze Nachrichten getrennt", shortMessages.Entries.Count, 2);

        // Ohne Zähler: Wiederholtes steht als eigene Zeile da, nie als verdoppelter Block.
        var same = new List<ChatEntry>();
        foreach (var (type, text, second) in new[]
        {
            (XivChatType.Yell, FullPart, 0), (XivChatType.Yell, FullPart, 2), (XivChatType.Yell, FullPart, 4),
            (XivChatType.SystemMessage, "Das geht nicht.", 5), (XivChatType.SystemMessage, "Das geht nicht.", 6),
        })
        {
            MessageMerger.Append(same, new ChatEntry(same.Count + 1, Start.AddSeconds(second), type, "A", null, text));
        }

        Check.Equal("Einreihen: Wiederholtes einzeln", same.Count, 5);
        Check.True("Einreihen: und unverändert", same.Take(3).All(entry => entry.Text == FullPart));
        MessageMerger.Append(same, new ChatEntry(6, Start.AddSeconds(7), XivChatType.Yell, "A", null, "ende"));
        Check.Equal("Einreihen: die Fortsetzung hängt am letzten", same[2].Text, FullPart + " ende");

        var afterRest = new Log()
            .Receive(XivChatType.Say, "A", FullPart, 0)
            .Receive(XivChatType.Say, "A", "ende", 1)
            .Receive(XivChatType.Say, "A", "neu", 2);
        Check.Equal("Block: nach kurzem Rest beginnt Neues", afterRest.Entries.Count, 2);

        var echo = new Log()
            .Receive(XivChatType.Echo, "", FullPart, 0, own: true)
            .Receive(XivChatType.Echo, "", "[Plugin] Fertig.", 0.5)
            .Receive(XivChatType.Echo, "", "ende", 1, own: true);
        Check.Equal("Block: auch beim eigenen /echo", echo.Entries.Count, 2);
        Check.Equal("Block: und ohne fremde Zeilen darin", echo.Entries[0].Text, FullPart + " ende");

        var plugins = new Log()
            .Receive(XivChatType.Echo, "", "[Plugin A] " + FullPart, 0)
            .Receive(XivChatType.Echo, "", "[Plugin B] Etwas anderes.", 1);
        Check.Equal("Block: Echo verschiedener Plugins bleibt getrennt", plugins.Entries.Count, 2);

        var combatLog = new Log()
            .Receive((XivChatType)41, "", FullPart, 0)
            .Receive((XivChatType)41, "", FullPart, 1);
        Check.Equal("Block: nie im Kampflog", combatLog.Entries.Count, 2);
    }

    /// <summary>Vor einem langen Link endet ein Teil früh; trotzdem gehört er zum selben Block.</summary>
    private static void LongLinksStayInOneBlock()
    {
        foreach (var mark in Enum.GetValues<ContinuationMark>())
        {
            foreach (var length in new[] { 60, 120, 180, 200, 220, 236, 245, 250 })
            {
                // Mit " (1/3)" dahinter passt so ein Link in keine Nachricht und wird selbst geteilt.
                if (mark == ContinuationMark.Numbered && length == 250)
                    continue;

                var link = "https://example.com/" + new string('x', length - 20);
                foreach (var before in new[] { 2, 8, 30, 60, 90 })
                {
                    var body = string.Join(' ', Enumerable.Repeat("wort", before)) + " " + link + " und danach noch etwas mehr.";
                    var log = new Log();
                    var second = 0.0;
                    foreach (var part in MessageSplitter.Split("/em " + body, mark).Parts)
                        log.Receive(XivChatType.CustomEmote, "Aria", part.Message["/em ".Length..], second += 1.5);

                    Check.Equal($"Link {length} nach {before} Wörtern, {mark}", string.Join("¦", log.Entries.Select(entry => entry.Text)), body);
                }
            }
        }

        var almost = new Log()
            .Receive(XivChatType.Say, "A", "Schau mal:", 0)
            .Receive(XivChatType.Say, "A", "https://example.com/" + new string('x', 200), 2);
        Check.Equal("Link: passte noch dahinter, also eine neue Nachricht", almost.Entries.Count, 2);

        var japanese = new Log()
            .Receive(XivChatType.Say, "A", "はい", 0)
            .Receive(XivChatType.Say, "A", new string('あ', 254), 2);
        Check.Equal("Link: Japanisch ohne Leerzeichen ist keiner", japanese.Entries.Count, 2);

        // Der Link klebt am Text davor oder dahinter, und ein Satzende böte sich früher zum Teilen an.
        var long150 = "https://example.com/" + new string('x', 130);
        foreach (var (what, body) in new[]
        {
            ("Japanisch gleich dahinter", string.Join(' ', Enumerable.Repeat("wort", 18)) + $" {long150}日本語のテキストです。" + string.Concat(Enumerable.Repeat("これは長い文章です。", 5))),
            ("Wort gleich davor", $"Er nickt ihr zu und sagt dann leise: Na gut. 日本語です。 Und hier folgt noch etwas ohne einen Punktsiehe{long150} " + string.Join(' ', Enumerable.Repeat("wort", 40))),
            ("am Anfang", $"Hier: {long150}{long150} " + string.Join(' ', Enumerable.Repeat("wort", 30))),
        })
        {
            foreach (var mark in Enum.GetValues<ContinuationMark>())
            {
                var log = new Log();
                var second = 0.0;
                foreach (var part in MessageSplitter.Split(body, mark).Parts)
                    log.Receive(XivChatType.Say, "Aria", part.Shown, second += 1.5);

                Check.Equal($"Link: {what}, {mark}", log.Entries.Count, 1);
            }
        }

        Check.Equal("Erstes Wort: bis zum Leerzeichen", MessageSplitter.FirstWordLength("Hallo du"), 5);
        Check.Equal("Erstes Wort: Japanisch", MessageSplitter.FirstWordLength("日本語"), 1);
        Check.Equal("Erstes Wort: Link vor Japanisch", MessageSplitter.FirstWordLength("a.de日本"), 5);
        Check.Equal("Erstes Wort: leer", MessageSplitter.FirstWordLength(string.Empty), 0);
    }

    /// <summary>Wird die Uhr zurückgestellt, hängt nichts Fremdes am letzten Block.</summary>
    private static void ClockMayJump()
    {
        var full = new string('a', 200);
        Log After(double seconds) => new Log().Receive(XivChatType.Say, "A", full, 0).Receive(XivChatType.Say, "A", "Und weiter.", seconds);

        Check.Equal("Uhr: eine Stunde zurück ist eine neue Nachricht", After(-3600).Entries.Count, 2);
        Check.Equal("Uhr: eine halbe Sekunde zurück stört nicht", After(-0.5).Entries.Count, 1);
        Check.Equal("Uhr: eine Stunde vor ist eine neue Nachricht", After(3600).Entries.Count, 2);
        Check.Equal("Uhr: gleich danach gehört es dazu", After(2).Entries.Count, 1);

        var lines = new List<ChatEntry> { Dividers.Create(1, new DateTime(2027, 1, 2, 3, 0, 0), "Neue Gruppe") };
        Dividers.Add(lines, Dividers.Create(2, new DateTime(2027, 1, 2, 2, 0, 5), "Neuer Inhalt"));
        Check.Equal("Uhr: Trennlinien bleiben getrennt", lines.Count, 2);
    }

    private static void SplitMessageBecomesOneBlock()
    {
        var longText = string.Join(' ', Enumerable.Repeat("wort", 200));
        var body = "lehnt sich an. \"" + longText + "\" Dann geht es weiter.";
        var log = new Log();

        var second = 0.0;
        var parts = MessageSplitter.Split("/em " + body).Parts;
        foreach (var part in parts)
        {
            log.Receive(XivChatType.CustomEmote, "Aria", part.Source, second)
                .Receive(XivChatType.Say, "Bo", "dazwischen", second + 0.5);
            second += 1.5;
        }

        var block = log.Entries.Single(entry => entry.SenderName == "Aria");
        Check.Equal("Block: ganzer Text", block.Text, body);
        Check.Equal("Block: steht an seinem Anfang", log.Entries[0].SenderName, "Aria");

        // Je Teil kamen zwei Nachrichten an, der letzte Teil war die vorletzte.
        Check.Equal("Block: kennt den neuesten Teil", block.LastId, parts.Count * 2L - 1);
        Check.Equal(
            "Block: Rede über Teile hinweg",
            HighlightSegmenter.Speech(block.Text).Single(segment => segment.IsHighlighted).Text,
            "\"" + longText + "\"");
    }
}
