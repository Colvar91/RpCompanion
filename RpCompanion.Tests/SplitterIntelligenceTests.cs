using System.Diagnostics;
using System.Globalization;
using System.Text;
using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>
/// Der Splitter versteht den Text: Abkürzungen, Platzhalter, Emojis, Handlungen und Rede.
/// Er sucht die beste Aufteilung als Ganzes und kann Fortsetzungen kennzeichnen, die der
/// Empfänger wieder entfernt.
/// </summary>
public static class SplitterIntelligenceTests
{
    private static readonly DateTime Start = new(2026, 12, 22, 21, 0, 0);

    private const string Filler =
        "Sie wartet schon eine ganze Weile am Tresen und blickt immer wieder zur Tür hinüber, als erwarte sie jemanden";

    public static void Run()
    {
        Abbreviations();
        LeadingQuote();
        EdgeCases();
        SentenceEnds();
        Japanese();
        LockedPieces();
        SpanEdges();
        NoTinyRest();
        FewParts();
        Marks();
        ManualNumbering();
        Ellipsis();
        RandomTexts();
        Speed();
    }

    private static IReadOnlyList<string> Sources(string text, ContinuationMark mark = ContinuationMark.None) =>
        [.. MessageSplitter.Split(text, mark).Parts.Select(part => part.Source)];

    private static void Abbreviations()
    {
        // Danach steht jeweils ein großes Wort; ohne Kenntnis der Abkürzung sähe das wie ein Satzende aus.
        foreach (var (label, piece) in new[]
        {
            ("Titel", "bei Dr. Kim"),
            ("z. B.", "wie z. B. Ser Aymeric"),
            ("Ordnungszahl", "am 3. Tag des Festes"),
            ("Initiale", "mit J. Doe"),
        })
        {
            var text = $"{Filler} ganz Bestimmten {piece} und noch einige andere Leute aus der Stadt, die heute Abend in der Taverne erwartet werden und dort bis spät in die Nacht hinein feiern wollen";
            var parts = Sources(text);
            var dot = piece.LastIndexOf('.');
            var before = piece[..(dot + 1)];
            Check.True($"Abkürzung: {label} bleibt im Satz", parts.Count == 2 && !parts[0].EndsWith(before));
        }
    }

    /// <summary>Setzt die Teile so zusammen, wie es der Empfänger tut.</summary>
    private static string Rejoin(IEnumerable<OutgoingPart> parts) =>
        parts.Select(part => part.Source).Aggregate((before, next) => before + MessageSplitter.Gap(before, next) + next);

    /// <summary>Vorsorglich: Befehle kennen Angaben in Anführungszeichen, etwa /ac "Name".</summary>
    private static void LeadingQuote()
    {
        const string text = "/em wird sich einen Schluck von seinem Krug gönnen, doch wird man auch wieder zum Aura und der Narla selbst bicken. Doch lauscht man erst einmal den Worten, ehe man sich wieder Narla widmen wird. \"Feuer?\" Fragte der Hyur mit angehobenen Brauen. \"Nein hier brennt es nicht.\" Sprach man gen Narla und lächelt sie somit an.";
        var parts = MessageSplitter.Split(text).Parts;
        Check.True("Anführung: kein Teil beginnt damit", parts.All(part => !part.Source.StartsWith('"')));
        Check.True("Anführung: zwei Teile am Satzende", parts.Count == 2 && parts[0].Source.EndsWith("\"Feuer?\""));
        Check.Equal("Anführung: nichts verloren", Rejoin(parts), text[4..]);

        // Ohne Befehl geht der Text als Ganzes in den Kanal; dort ist das kein Problem.
        var plain = MessageSplitter.Split(text[4..]).Parts;
        Check.True("Anführung: ohne Befehl erlaubt", plain.Count == 2);
    }

    /// <summary>Was fast nur aus gemiedenen Stellen besteht, muss trotzdem rausgehen.</summary>
    private static void EdgeCases()
    {
        foreach (var (label, text) in new[]
        {
            ("Anführungszeichen", "/em " + new string('"', 300)),
            ("Plus", string.Join(' ', Enumerable.Repeat("+", 200))),
            ("Pfeile", string.Join(' ', Enumerable.Repeat("»", 200))),
            ("Auslassungen", string.Join(' ', Enumerable.Repeat("…", 200))),
            ("Sterne", new string('*', MessageSplitter.MaxInputChars)),
            ("halbe Zeichenpaare", new string('\uD83D', 300)),
            ("Japanisch geflüstert", "/tell Abcdefghijklmn Opqrstuvwxyzab@Cerberus " + new string('あ', 9900)),
        })
        {
            foreach (var mark in Enum.GetValues<ContinuationMark>())
            {
                var split = MessageSplitter.Split(text, mark);
                Check.True(
                    $"Randfall: {label} mit {mark}",
                    split.Error is null && split.Parts.All(part =>
                        part.Shown.Length <= MessageSplitter.PartChars
                        && Encoding.UTF8.GetByteCount(part.Message) <= MessageSplitter.MaxBytes));
            }
        }
    }

    /// <summary>Der Schnitt steht im Text als |.</summary>
    private static (BreakKind Kind, int Cost) Rate(string marked)
    {
        var cut = marked.IndexOf('|');
        var map = BreakMap.Analyze(marked.Remove(cut, 1));
        return (map.Kind(cut), map.Cost(cut));
    }

    private static void SentenceEnds()
    {
        foreach (var text in new[] { "Oh no.| He left.", "Never mind.| He left.", "So do I.| He left.", "Er nickt.| Dann ging er." })
            Check.Equal($"Satzende: {text}", Rate(text), (BreakKind.Sentence, BreakMap.SentenceCost));

        foreach (var text in new[] { "bei Dr.| Kim", "wie z.| B. dort", "am 3.| Tag", "mit J.| Doe" })
            Check.Equal($"Kein Satzende: {text}", Rate(text).Kind, BreakKind.Word);

        Check.True("Satzende: Rede in einer Handlung", Rate("*\"Gut so.\"*| Dann ging er.").Cost <= BreakMap.SpanEdgeCost);
    }

    private static void Japanese()
    {
        foreach (var text in new[] { "「行くよ。|」と言った。", "彼は見つめた|。そして", "彼は「|行くよ」と", "え！|？本当。" })
            Check.Equal($"Japanisch: kein Schnitt hier: {text}", Rate(text).Kind, BreakKind.Hard);

        Check.True("Japanisch: in der Rede teurer als danach", Rate("「行くよ。|待って。」と").Cost > Rate("「行くよ。待って。」|と").Cost);
    }

    private static void LockedPieces()
    {
        // Ohne ein einziges Leerzeichen: Geteilt wird nur zwischen ganzen Platzhaltern.
        var placeholders = string.Concat(Enumerable.Repeat("<t><se.1>", 60));
        Check.True(
            "Platzhalter: nie zerteilt",
            Sources(placeholders).All(part => part.Replace("<t>", "").Replace("<se.1>", "").Length == 0));

        // Emojis mit Hautfarbe und zusammengesetzte bleiben ganz.
        var emoji = string.Concat(Enumerable.Repeat("👍🏽👨‍👩‍👧", 80));
        var emojiParts = Sources(emoji);
        Check.True("Emoji: mehrere Teile", emojiParts.Count > 1);
        Check.True(
            "Emoji: nie zerteilt",
            emojiParts.All(part => Elements(part).All(element => element is "👍🏽" or "👨‍👩‍👧")));

        // Eine Webadresse wird nur geteilt, wenn es nicht anders geht.
        var url = "https://example.com/" + new string('x', 60);
        var withUrl = $"{Filler} und schreibt {url} auf einen Zettel, den sie dem Fremden über den Tresen schiebt, ohne ein Wort zu sagen";
        Check.True("Adresse: bleibt ganz", Sources(withUrl).Count(part => part.Contains(url)) == 1);
    }

    private static void SpanEdges()
    {
        // Kein Satzende, kein Komma: Die Grenze der Handlung ist die beste Stelle.
        const string text =
            "Sie lacht leise vor sich hin und meint dann dass das alles schon in Ordnung sei und sie sich keine Sorgen machen müsse wegen der Sache von gestern "
            + "*zieht eine Augenbraue hoch und mustert ihn dabei ziemlich lange* "
            + "bevor sie ganz ruhig weiterredet als wäre überhaupt nichts gewesen zwischen den beiden";
        var parts = Sources(text);
        Check.True("Handlung: an ihrer Grenze geteilt", parts.Count == 2 && (parts[0].EndsWith('*') || parts[1].StartsWith('*')));
        Check.True("Handlung: Sternchen bleiben paarweise", parts.All(part => part.Count(c => c == '*') % 2 == 0));

        // Rede in Anführungszeichen ebenso.
        const string speech =
            "Er dreht sich langsam zu ihr um und sieht sie eine Weile schweigend an während draußen der Regen gegen die Scheiben trommelt "
            + "\"Ich habe dich gesucht, überall in der Stadt und am Hafen\" "
            + "sagt er dann leise und setzt sich auf den freien Stuhl neben ihr am Fenster";
        var spoken = Sources(speech);
        Check.True("Rede: nicht mittendrin", spoken.All(part => part.Count(c => c == '"') % 2 == 0));
    }

    private static void NoTinyRest()
    {
        // Ein langer Satz knapp über der Grenze: Kein einzelnes Wort bleibt übrig.
        var text = $"{Filler} ganz Bestimmten, den sie seit Jahren nicht gesehen hat und der ihr damals versprochen hatte, eines Tages zurückzukommen und sie mit auf eine lange Reise zu nehmen";
        var parts = Sources(text);
        Check.True("Rest: nicht winzig", parts.Count == 2 && parts[^1].Length >= 40);
    }

    private static void FewParts()
    {
        var random = new Random(11);
        string[] words = ["und", "sie", "lacht", "leise", "Tresen", "Abend", "Taverne", "Weile", "geht", "dann", "weiter"];
        for (var n = 0; n < 300; n++)
        {
            var text = string.Join(' ', Enumerable.Range(0, random.Next(60, 400)).Select(_ => words[random.Next(words.Length)]));
            var parts = Sources(text).Count;
            Check.True($"Wenige Teile: höchstens einer mehr als nötig ({n})", parts <= Fewest(text) + 1);
        }

        // Damit jeder Teil mit einem Satz endet, darf es ein Viertel mehr werden, aber nicht mehr.
        var sentences = string.Join(' ', Enumerable.Repeat("Sie lehnt sich an den Tresen und mustert den Fremden eine Weile.", 30));
        var sentenceParts = Sources(sentences);
        Check.True("Wenige Teile: jeder endet mit einem Satz", sentenceParts.All(part => part.EndsWith('.')));
        Check.True("Wenige Teile: höchstens ein Viertel mehr", sentenceParts.Count <= Fewest(sentences) * 5 / 4);
    }

    /// <summary>So wenige Teile wären es mindestens, wenn man jeden bis zum letzten Leerzeichen füllt.</summary>
    private static int Fewest(string text)
    {
        var count = 0;
        for (var position = 0; position < text.Length; count++)
        {
            if (text.Length - position <= MessageSplitter.PartChars)
                return count + 1;

            var cut = text.LastIndexOf(' ', position + MessageSplitter.PartChars);
            position = cut + 1;
        }

        return count;
    }

    private static void Marks()
    {
        var body = string.Join(' ', Enumerable.Repeat("Sie lehnt sich an den Tresen und mustert den Fremden eine Weile.", 14));
        foreach (var mark in Enum.GetValues<ContinuationMark>())
        {
            var split = MessageSplitter.Split("/em " + body, mark);
            var parts = split.Parts;
            Check.True($"Zeichen {mark}: mehrere Teile", parts.Count > 2);

            for (var i = 0; i < parts.Count; i++)
            {
                var expected = ContinuationMarks.For(mark, i + 1, parts.Count);
                Check.True($"Zeichen {mark}: am Ende von Teil {i + 1}", parts[i].Shown == parts[i].Source + expected);
                Check.True($"Zeichen {mark}: Befehl und Text", parts[i].Message == "/em " + parts[i].Shown);
                Check.True($"Zeichen {mark}: höchstens 255 Zeichen", parts[i].Shown.Length <= MessageSplitter.PartChars);
                Check.True($"Zeichen {mark}: höchstens 500 Byte", Encoding.UTF8.GetByteCount(parts[i].Message) <= MessageSplitter.MaxBytes);
            }

            Check.Equal($"Zeichen {mark}: Rest ohne Zeichen", Rejoin(parts), body);

            var blocks = Receive(parts.Select(part => part.Shown), seconds: 1);
            Check.Equal($"Zeichen {mark}: beim Empfänger ein Block", blocks.Count, 1);
            Check.Equal($"Zeichen {mark}: Zeichen verschwinden", blocks[0].Text, body);
        }

        // Nach dem letzten nummerierten Teil kommt nichts mehr dazu, auch kein voller Text.
        var numbered = MessageSplitter.Split(body, ContinuationMark.Numbered).Parts.Select(part => part.Shown).ToList();
        var done = Receive([.. numbered, new string('a', 240)], seconds: 1);
        Check.True("Nummern: danach fertig", done.Count == 2 && done[0].IsComplete);
    }

    private static void ManualNumbering()
    {
        var first = $"{Filler} ganz Bestimmten. (1/2)";
        const string second = "Dann geht die Tür auf. (2/2)";
        var expected = $"{Filler} ganz Bestimmten. Dann geht die Tür auf.";

        var slow = Receive([first, second], seconds: 40);
        Check.True("Von Hand: auch nach 40 Sekunden ein Block", slow.Count == 1 && slow[0].Text == expected);

        // Hat inzwischen jemand anderes geschrieben, gilt nur die kurze Pause.
        var entries = new List<ChatEntry>();
        Add(entries, Entry(first, 0));
        Add(entries, Entry("Hallo zusammen!", 10) with { SenderName = "Bo Stone" });
        Add(entries, Entry(second, 40));
        Check.Equal("Von Hand: nicht über andere hinweg", entries.Count, 3);

        Check.Equal("Von Hand: neue Zählung beginnt Neues", Receive([first, "Neues Thema. (1/2)"], seconds: 5).Count, 2);
    }

    private static void Ellipsis()
    {
        // Ein kurzes "…" ist ein Satz und kein Hinweis.
        Check.Equal("Auslassung: kurz bleibt", Receive(["Na ja …", "Gut."], seconds: 1).Count, 2);

        // Lang und mit "…", aber erst nach 20 Sekunden: wohl ein neuer Gedanke.
        var trailing = $"{Filler} ganz Bestimmten …";
        Check.Equal("Auslassung: später getrennt", Receive([trailing, "Dann geht die Tür auf."], seconds: 20).Count, 2);

        // Ein Pfeil ist eindeutig.
        var arrow = Receive([$"{Filler} ganz Bestimmten →", "Dann geht die Tür auf."], seconds: 20);
        Check.True("Pfeil: auch nach 20 Sekunden", arrow.Count == 1 && arrow[0].Text == $"{Filler} ganz Bestimmten Dann geht die Tür auf.");
    }

    private static void RandomTexts()
    {
        var random = new Random(5);
        string[] pieces =
        [
            "Sie", "nickt.", "*lächelt*", "\"Gut so!\"", "und", "aber,", "Dr.", "z. B.", "3.", "lange", "Straße", "über",
            "…", "„Wirklich?“", "<seufzt>", "[leise]", "<t>", "👍🏽", "見つめた。", "彼女は", "、", PhraseBook.Mark("Hallo!"),
            "+", "»", "(1/2)", "//", "no.", "I.", "「行くよ。」", "\u3000",
            "https://example.com/rp", new('x', 40), "Wort", "Abend.",
        ];
        string[] prefixes = ["", "/s ", "/em ", "/p ", "/tell Aria Wind@Shiva "];
        var marks = Enum.GetValues<ContinuationMark>();

        for (var n = 0; n < 1500; n++)
        {
            var prefix = prefixes[random.Next(prefixes.Length)];
            var mark = marks[random.Next(marks.Length)];
            var body = string.Join(' ', Enumerable.Range(0, random.Next(1, 300)).Select(_ => pieces[random.Next(pieces.Length)])).Trim();
            if (prefix.Length + body.Length > MessageSplitter.MaxInputChars || (prefix.Length == 0 && body.StartsWith('/')))
                continue;

            var split = MessageSplitter.Split(prefix + body, mark);
            Check.Equal("Zufall: kein Fehler", split.Error, null);
            if (split.Parts.Count < 2)
                continue;

            foreach (var part in split.Parts)
            {
                Check.True("Zufall: Befehl, Text, Zeichen", part.Message == prefix + part.Shown && part.Shown.StartsWith(part.Source));
                Check.True("Zufall: höchstens 255 Zeichen", part.Shown.Length <= MessageSplitter.PartChars);
                Check.True("Zufall: höchstens 500 Byte", Encoding.UTF8.GetByteCount(part.Message) <= MessageSplitter.MaxBytes);
                Check.True("Zufall: Begriffe ganz", part.Source.Count(c => c == PhraseBook.Open) == part.Source.Count(c => c == PhraseBook.Close));
                Check.True("Zufall: Teil steht an seiner Stelle", (prefix + body).AsSpan(part.Start).StartsWith(part.Source));
                Check.True(
                    "Zufall: hinter dem Befehl kein Anführungszeichen",
                    prefix.Length == 0 || part == split.Parts[0] || !part.Source.StartsWith('"'));
                Check.True("Zufall: ohne Befehl kein Schrägstrich am Anfang", prefix.Length > 0 || !part.Message.StartsWith('/'));
            }

            var sources = split.Parts.Select(part => part.Source).ToList();
            Check.Equal("Zufall: nichts verloren", string.Concat(sources).Replace(" ", ""), body.Replace(" ", ""));

            // Beim Empfänger wird es ein Block, ohne Fortsetzungszeichen.
            var blocks = Receive(split.Parts.Select(part => part.Shown), seconds: PartPacing.Longest + 0.5);
            var joined = blocks.Count == 1 && blocks[0].Text == Rejoin(split.Parts);
            Check.True("Zufall: ein Block", joined);
            if (!joined && Check.Failed <= 3)
            {
                Console.WriteLine($"  Zeichen {mark}, {blocks.Count} Blöcke, Teile:");
                foreach (var part in split.Parts)
                    Console.WriteLine($"  [{part.Shown.Length}] …{part.Shown[Math.Max(0, part.Shown.Length - 40)..]}");
            }
        }
    }

    private static void Speed()
    {
        var text = string.Join(' ', Enumerable.Repeat("Sie lehnt sich an den Tresen, *lächelt* und sagt: \"Gut so!\"", 200))[..MessageSplitter.MaxInputChars].TrimEnd();
        MessageSplitter.Split(text);

        var watch = Stopwatch.StartNew();
        var split = MessageSplitter.Split(text, ContinuationMark.Numbered);
        watch.Stop();
        Check.True($"Tempo: 10000 Zeichen in {watch.ElapsedMilliseconds} ms", split.Error is null && watch.ElapsedMilliseconds < 250);
    }

    private static IEnumerable<string> Elements(string text)
    {
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
            yield return enumerator.GetTextElement();
    }

    private static ChatEntry Entry(string text, double second) =>
        new(0, Start.AddSeconds(second), XivChatType.CustomEmote, "Aria Wind", "Shiva", text);

    /// <summary>Was beim Empfänger entsteht, wenn die Teile so viele Sekunden auseinander ankommen.</summary>
    private static List<ChatEntry> Receive(IEnumerable<string> parts, double seconds)
    {
        var entries = new List<ChatEntry>();
        var time = 0d;
        foreach (var part in parts)
        {
            Add(entries, Entry(part, time));
            time += seconds;
        }

        return entries;
    }

    private static void Add(List<ChatEntry> entries, ChatEntry entry)
    {
        var id = entries.Count + 1;
        entry = entry with { Id = id, LastId = id };
        var at = MessageMerger.FindContinued(entries, entry);
        if (at >= 0)
            entries[at] = MessageMerger.Merge(entries[at], entry);
        else
            entries.Add(entry);
    }
}
