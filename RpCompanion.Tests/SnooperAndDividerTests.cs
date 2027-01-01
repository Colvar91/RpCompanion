using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Snooper folgt dem Ziel; Trennlinien markieren neue Gruppen und Inhalte.</summary>
public static class SnooperAndDividerTests
{
    private static readonly DateTime Start = new(2026, 12, 13, 20, 0, 0);

    public static void Run()
    {
        SnooperFollowsTarget();
        SnooperShowsOnlyThePerson();
        GroupChanges();
        DividersJoinAndRepeat();
        DividersStopMerges();
    }

    private static ChatEntry Entry(long id, XivChatType type, string sender, string? world, string text, int seconds = 0) =>
        new(id, Start.AddSeconds(seconds), type, sender, world, text);

    private static void SnooperFollowsTarget()
    {
        var snooper = new Snooper();
        Check.Equal("Snooper: anfangs niemand", snooper.Person, null);

        snooper.Follow("Aria Wind", "Shiva");
        Check.Equal("Snooper: folgt dem Ziel", snooper.Person, ("Aria Wind", "Shiva"));

        snooper.Follow(null, null);
        Check.Equal("Snooper: ohne Ziel bleibt die letzte Person", snooper.Person, ("Aria Wind", "Shiva"));

        snooper.TogglePin();
        snooper.Follow("Bo Stone", "Odin");
        Check.True("Snooper: festgehalten", snooper.Pinned);
        Check.Equal("Snooper: festgehalten folgt nicht", snooper.Person, ("Aria Wind", "Shiva"));

        snooper.TogglePin();
        snooper.Follow("Bo Stone", "Odin");
        Check.Equal("Snooper: losgelassen folgt wieder", snooper.Person, ("Bo Stone", "Odin"));

        snooper.Clear();
        snooper.TogglePin();
        Check.True("Snooper: ohne Person kein Festhalten", !snooper.Pinned);
        Check.Equal("Snooper: leer nach dem Ausloggen", snooper.Person, null);
    }

    private static void SnooperShowsOnlyThePerson()
    {
        var snooper = new Snooper();
        snooper.Follow("Aria Wind", "Shiva");

        Check.True("Snooper: Emote", snooper.Shows(Entry(1, XivChatType.CustomEmote, "Aria Wind", "Shiva", "lächelt.")));
        Check.True("Snooper: Standard-Emote", snooper.Shows(Entry(2, XivChatType.StandardEmote, "Aria Wind", "Shiva", "Aria Wind winkt.")));
        // Manche Versionen des Spiels nennen bei Emotes keinen Absender, der Name steht nur im Text.
        var unsent = Entry(20, XivChatType.StandardEmote, string.Empty, null, "Aria Wind winkt Bo Stone zu.") with
        {
            Links = [new PlayerLink(0, 9, "Aria Wind", "Shiva", 7), new PlayerLink(16, 8, "Bo Stone", "Odin", 8)],
        };
        Check.True("Snooper: Emote ohne Absender", snooper.Shows(unsent));
        Check.True("Snooper: ohne Absender nicht Gleichnamige anderer Welt", !snooper.Shows(
            unsent with { Links = [new PlayerLink(0, 9, "Aria Wind", "Odin", 8)] }));
        Check.True("Snooper: Angesprochene ist nicht, wer es tut", !snooper.Shows(
            unsent with { Text = "Du winkst Aria Wind zu.", Links = [new PlayerLink(10, 9, "Aria Wind", "Shiva", 7)] }));

        Check.True("Snooper: Sagen", snooper.Shows(Entry(3, XivChatType.Say, "Aria Wind", "Shiva", "Hallo!")));
        Check.True("Snooper: Rufen", snooper.Shows(Entry(4, XivChatType.Yell, "Aria Wind", "Shiva", "Hey!")));
        Check.True("Snooper: ohne Welt im Chat", snooper.Shows(Entry(5, XivChatType.CustomEmote, "Aria Wind", null, "nickt.")));
        Check.True("Snooper: nicht andere", !snooper.Shows(Entry(6, XivChatType.CustomEmote, "Bo Stone", "Odin", "nickt.")));
        Check.True("Snooper: nicht Gleichnamige anderer Welt", !snooper.Shows(Entry(7, XivChatType.CustomEmote, "Aria Wind", "Odin", "nickt.")));
        Check.True("Snooper: nicht Gruppe", !snooper.Shows(Entry(8, XivChatType.Party, "Aria Wind", "Shiva", "Los geht's")));
        Check.True("Snooper: nicht Flüstern", !snooper.Shows(Entry(9, XivChatType.TellIncoming, "Aria Wind", "Shiva", "Psst")));
        Check.True("Snooper: niemand verfolgt zeigt nichts", !new Snooper().Shows(Entry(10, XivChatType.Say, "Aria Wind", "Shiva", "Hallo!")));
    }

    private static void GroupChanges()
    {
        var group = new GroupChange();
        Check.True("Gruppe: Stand beim Einloggen zählt nicht", !group.Update([11, 12]));
        Check.True("Gruppe: jemand kommt dazu", !group.Update([11, 12, 13]));
        Check.True("Gruppe: jemand geht", !group.Update([12, 13]));
        Check.True("Gruppe: aufgelöst", !group.Update([]));
        Check.True("Gruppe: aus keiner in eine", group.Update([21]));
        Check.True("Gruppe: dieselbe bleibt", !group.Update([21, 22]));
        Check.True("Gruppe: lauter andere Leute", group.Update([31, 32, 33]));

        group.Reset();
        Check.True("Gruppe: nach dem Ausloggen wieder Ausgangslage", !group.Update([41]));
        Check.True("Gruppe: unbekannte Nummer zählt nicht", !new GroupChange().Update([0]) && WithZero());

        static bool WithZero()
        {
            var g = new GroupChange();
            g.Update([]);
            return !g.Update([0]);
        }
    }

    private static void DividersJoinAndRepeat()
    {
        var entries = new List<ChatEntry> { Entry(1, XivChatType.Party, "Aria Wind", "Shiva", "Bereit?") };

        Dividers.Add(entries, Dividers.Create(2, Start.AddSeconds(10), "Neuer Inhalt: Sastasha"));
        Check.Equal("Trennlinie: angehängt", entries.Count, 2);
        Check.True("Trennlinie: als solche markiert", entries[1].IsDivider);

        // Neue Gruppe kurz danach: eine Linie.
        var joined = Dividers.Add(entries, Dividers.Create(3, Start.AddSeconds(14), "Neue Gruppe"));
        Check.Equal("Trennlinie: kurz danach vereint", entries.Count, 2);
        Check.True("Trennlinie: vereinte kommt in die Textdatei", joined);
        Check.Equal("Trennlinie: vereinter Text", entries[1].Text, "Neuer Inhalt: Sastasha · Neue Gruppe");

        // Eine Systemmeldung dazwischen gehört nicht zum Gruppenverlauf.
        entries.Add(Entry(4, XivChatType.SystemMessage, "", null, "Die Prüfung beginnt.", 15));
        var repeated = Dividers.Add(entries, Dividers.Create(5, Start.AddSeconds(40), "Neue Gruppe"));
        Check.Equal("Trennlinie: dieselbe nicht zweimal", entries.Count, 3);
        Check.True("Trennlinie: entfallene kommt auch nicht in die Textdatei", !repeated);

        Dividers.Add(entries, Dividers.Create(6, Start.AddSeconds(60), "Neuer Inhalt: Halatali"));
        Check.Equal("Trennlinie: später eine eigene", entries.Count, 4);

        entries.Add(Entry(7, XivChatType.Party, "Bo Stone", "Odin", "Hallo zusammen", 70));
        Dividers.Add(entries, Dividers.Create(8, Start.AddSeconds(71), "Neue Gruppe"));
        Check.Equal("Trennlinie: nach Gruppenchat eine eigene", entries.Count, 6);

        Check.Equal("Trennlinie: Großbuchstabe vorn", Dividers.Capitalize("the Navel"), "The Navel");
        Check.Equal("Trennlinie: Japanisch bleibt", Dividers.Capitalize("サスタシャ浸食洞"), "サスタシャ浸食洞");
        Check.Equal("Trennlinie: in der Textdatei", ChatLine.ForArchive(entries[5]), "[20:01] ---- Neue Gruppe ----");
    }

    private static void DividersStopMerges()
    {
        var entries = new List<ChatEntry>
        {
            Entry(1, XivChatType.Party, "Aria Wind", "Shiva", "gg"),
            Dividers.Create(2, Start.AddSeconds(5), "Neue Gruppe"),
        };

        var full = new string('a', 240);
        entries.Insert(1, Entry(4, XivChatType.CustomEmote, "Aria Wind", "Shiva", full, 1));
        Check.Equal(
            "Trennlinie: geteiltes Emote nicht über die Linie",
            MessageMerger.FindContinued(entries, Entry(5, XivChatType.CustomEmote, "Aria Wind", "Shiva", "weiter", 6)),
            -1);
    }
}

/// <summary>Gesendete Teile am Text wiedererkennen.</summary>
public static class PartEchoTests
{
    public static void Run()
    {
        Check.True("Echo: gleicher Text", PartEcho.Matches("Hallo zusammen.", "Hallo zusammen."));
        Check.True("Echo: Leerzeichen am Rand", PartEcho.Matches(" Hallo  zusammen. ", "Hallo zusammen."));
        Check.True("Echo: anderer Text", !PartEcho.Matches("Hallo zusammen!", "Hallo zusammen."));
        Check.True("Echo: leer zählt nicht", !PartEcho.Matches("", ""));
        Check.True("Echo: Japanisch", PartEcho.Matches("こんにちは。", "こんにちは。"));
    }
}
