using System.Text;
using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Teilen am Satzende, Zusammensetzen beim Empfänger und der Takt beim Senden.</summary>
public static class SplitterSentenceTests
{
    private const string Sentence = "Sie lehnt sich an den Tresen und mustert den Fremden eine Weile.";

    public static void Run()
    {
        PrefersSentenceEnds();
        StaysLongEnough();
        Japanese();
        StillMerges();
        Pacing();
    }

    private static void PrefersSentenceEnds()
    {
        var text = string.Join(' ', Enumerable.Repeat(Sentence, 12));
        var parts = MessageSplitter.Split("/em " + text).Parts;

        Check.True("Satzende: mehrere Teile", parts.Count > 1);
        Check.True("Satzende: jeder Teil endet mit einem Satz", parts.All(part => part.Source.EndsWith('.')));
        Check.Equal("Satzende: nichts verloren", string.Join(' ', parts.Select(part => part.Source)), text);

        // Rede, die mit einem Satz endet, zählt als Satzende.
        var speech = string.Join(' ', Enumerable.Repeat("Er nickt. \"Gut, dann gehen wir jetzt los!\" sagt er leise und lacht.", 8));
        var spoken = MessageSplitter.Split(speech).Parts;
        Check.True("Satzende: nach Satzzeichen oder Rede", spoken.SkipLast(1).All(part => part.Source[^1] is '.' or '"'));
    }

    private static void StaysLongEnough()
    {
        // Ein Satzende ganz früh, danach ein langer Satz ohne Punkt: lieber dort nicht schneiden.
        var text = "Ja. " + string.Join(' ', Enumerable.Repeat("und dann ging sie weiter", 30));
        var parts = MessageSplitter.Split(text).Parts;
        Check.True("Satzende: nicht zu kurz", parts.SkipLast(1).All(part => part.Source.Length >= MessageMerger.FullPartChars));
    }

    private static void Japanese()
    {
        var sentence = "彼女はカウンターにもたれて、しばらく見知らぬ人を見つめた。";
        var text = string.Concat(Enumerable.Repeat(sentence, 20));
        var parts = MessageSplitter.Split("/em " + text).Parts;

        Check.True("Japanisch: am Satzende", parts.SkipLast(1).All(part => part.Source.EndsWith('。')));
        Check.True(
            "Japanisch: lang genug",
            parts.SkipLast(1).All(part => Encoding.UTF8.GetByteCount(part.Source) >= MessageMerger.FullPartBytes));
        Check.True("Japanisch: höchstens 500 Byte", parts.All(part => Encoding.UTF8.GetByteCount(part.Message) <= MessageSplitter.MaxBytes));
        Check.Equal("Japanisch: nichts verloren", string.Concat(parts.Select(part => part.Source)), text);
    }

    private static void StillMerges()
    {
        foreach (var (label, text) in new[]
        {
            ("Prosa", string.Join(' ', Enumerable.Repeat(Sentence, 20))),
            ("Japanisch", string.Concat(Enumerable.Repeat("彼女はカウンターにもたれて、見つめた。", 40))),
        })
        {
            var entries = new List<ChatEntry>();
            foreach (var part in MessageSplitter.Split("/em " + text).Parts)
            {
                var next = new ChatEntry(entries.Count + 1, DateTime.Now, XivChatType.CustomEmote, "A B", null, part.Source);
                var at = MessageMerger.FindContinued(entries, next);
                if (at >= 0)
                    entries[at] = MessageMerger.Merge(entries[at], next);
                else
                    entries.Add(next);
            }

            Check.Equal($"Satzende: {label} wird wieder ein Block", entries.Count, 1);
        }
    }

    private static void Pacing()
    {
        var start = new DateTime(2026, 12, 10, 20, 0, 0);
        var pacing = new PartPacing(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(4));

        pacing.Sent(start);
        Check.True("Takt: nicht vor der Pause", !pacing.CanSendNext(start.AddSeconds(1)));
        Check.True("Takt: wartet auf Bestätigung", !pacing.CanSendNext(start.AddSeconds(2)));
        Check.True("Takt: Fehler jetzt heißt abgelehnt", pacing.IsRejection(start.AddSeconds(2)));

        pacing.Confirmed();
        Check.True("Takt: bestätigt, weiter", pacing.CanSendNext(start.AddSeconds(2)));
        Check.True("Takt: nach Bestätigung kein Ablehnen mehr", !pacing.IsRejection(start.AddSeconds(2)));

        // Bestätigung schon vor Ablauf der Pause: die Pause gilt trotzdem.
        pacing.Sent(start);
        pacing.Confirmed();
        Check.True("Takt: Pause bleibt", !pacing.CanSendNext(start.AddSeconds(1)));

        // Kommt nichts, geht es nach der Wartezeit weiter.
        pacing.Sent(start);
        Check.True("Takt: nach Wartezeit weiter", pacing.CanSendNext(start.AddSeconds(4)) && pacing.GaveUp(start.AddSeconds(4)));
        Check.True("Takt: später Fehler zählt nicht", !pacing.IsRejection(start.AddSeconds(5)));
    }
}
