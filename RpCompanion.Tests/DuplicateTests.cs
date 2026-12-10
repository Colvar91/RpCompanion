using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Gleiche Meldungen zusammenfassen, ohne Verschiedenes zu verschlucken.</summary>
public static class DuplicateTests
{
    public static void Run()
    {
        var start = new DateTime(2026, 12, 10, 20, 0, 0);
        ChatEntry Entry(long id, XivChatType type, string sender, string text, int seconds = 0) =>
            new(id, start.AddSeconds(seconds), type, sender, null, text);

        var entries = new List<ChatEntry>
        {
            Entry(1, XivChatType.SystemMessage, "", "Du kannst das jetzt nicht tun."),
            Entry(2, XivChatType.Say, "Aria Wind", "Hallo!"),
        };

        var again = Entry(3, XivChatType.SystemMessage, "", "Du kannst das jetzt nicht tun.", 5) with { LastId = 3 };
        var at = Duplicates.FindRepeated(entries, again);
        Check.Equal("Doppelt: trotz Dazwischen gefunden", at, 0);

        entries[at] = Duplicates.Repeat(entries[at], again);
        Check.Equal("Doppelt: Zähler", entries[0].Repeats, 2);
        Check.Equal("Doppelt: zählt als neu für Ungelesen", entries[0].LastId, 3L);
        Check.Equal("Doppelt: Anzeige", Duplicates.Suffix(entries[0]), "  ×2");
        Check.Equal("Doppelt: einfach ohne Zähler", Duplicates.Suffix(entries[1]), "");

        Check.Equal("Doppelt: anderer Text bleibt", Duplicates.FindRepeated(entries, Entry(4, XivChatType.Say, "Aria Wind", "Hallo?", 6)), -1);
        Check.Equal("Doppelt: anderer Absender bleibt", Duplicates.FindRepeated(entries, Entry(4, XivChatType.Say, "Bo Stone", "Hallo!", 6)), -1);
        Check.Equal("Doppelt: anderer Kanal bleibt", Duplicates.FindRepeated(entries, Entry(4, XivChatType.Yell, "Aria Wind", "Hallo!", 6)), -1);
        Check.Equal("Doppelt: viel später neu", Duplicates.FindRepeated(entries, Entry(4, XivChatType.Say, "Aria Wind", "Hallo!", 600)), -1);
        Check.Equal("Doppelt: kurz darauf zusammen", Duplicates.FindRepeated(entries, Entry(4, XivChatType.Say, "Aria Wind", "Hallo!", 30)), 1);

        // Hat dieselbe Person inzwischen etwas anderes gesagt, ist es eine neue Zeile.
        entries.Add(Entry(5, XivChatType.Say, "Aria Wind", "Wie geht's?", 40));
        Check.Equal("Doppelt: nur die neueste des Absenders", Duplicates.FindRepeated(entries, Entry(6, XivChatType.Say, "Aria Wind", "Hallo!", 50)), -1);

        // Was aus der letzten Sitzung stammt, bekommt keine neuen Wiederholungen angehängt.
        var restored = new List<ChatEntry> { Entry(-1, XivChatType.SystemMessage, "", "Willkommen!") with { LastId = -1 } };
        Check.Equal("Doppelt: nicht über die Sitzungsgrenze", Duplicates.FindRepeated(restored, Entry(1, XivChatType.SystemMessage, "", "Willkommen!", 10)), -1);

        var block = new List<ChatEntry> { Entry(-1, XivChatType.CustomEmote, "A B", new string('x', 250)) with { LastId = -1 } };
        Check.Equal("Zusammensetzen: nicht über die Sitzungsgrenze", MessageMerger.FindContinued(block, Entry(1, XivChatType.CustomEmote, "A B", "weiter", 1)), -1);
    }
}
