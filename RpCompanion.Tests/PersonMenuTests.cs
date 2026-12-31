using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Das Menü zu einer Person: wem eine Kennung gehört und was gemeldet wird.</summary>
public static class PersonMenuTests
{
    private const ulong Me = 1;
    private const uint Shiva = 67;
    private const uint Odin = 66;

    private static readonly PersonId Aria = new(100, 200);
    private static readonly PersonId Bela = new(101, 201);

    public static void Run()
    {
        Identifies();
        NeverMixesUp();
        FindsWithoutWorld();
        Reports();
    }

    private static void Identifies()
    {
        var people = new PersonDirectory();
        Check.Equal("Kennung: anfangs unbekannt", people.Find("Aria Wind", "Shiva", Shiva), null);

        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.Identify(Aria, Me);
        people.Wrote("Bela Stein", "Odin", Odin);
        people.Identify(Bela, Me);
        Check.Equal("Kennung: erste Person", people.Find("Aria Wind", "Shiva", Shiva), Aria);
        Check.Equal("Kennung: zweite Person", people.Find("Bela Stein", "Odin", Odin), Bela);
        Check.Equal("Kennung: gleicher Name, andere Welt", people.Find("Aria Wind", "Odin", Odin), null);

        people.Clear();
        Check.Equal("Kennung: nach dem Ausloggen vergessen", people.Find("Aria Wind", "Shiva", Shiva), null);
    }

    /// <summary>Lieber keine Kennung als eine falsche: Sonst träfe es den Falschen.</summary>
    private static void NeverMixesUp()
    {
        var people = new PersonDirectory();

        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.WroteNobody();
        people.Identify(Bela, Me);
        Check.Equal("Kennung: gehört zu einer unterdrückten Nachricht", people.Find("Aria Wind", "Shiva", Shiva), null);

        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.Identify(new PersonId(Me, 2), Me);
        Check.Equal("Kennung: eigenes Flüstern nennt den Empfänger", people.Find("Aria Wind", "Shiva", Shiva), null);

        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.Identify(default, Me);
        Check.Equal("Kennung: 0 heißt unbekannt", people.Find("Aria Wind", "Shiva", Shiva), null);

        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.Identify(Aria, ownContentId: 0);
        Check.Equal("Kennung: solange offen ist, wer man selbst ist", people.Find("Aria Wind", "Shiva", Shiva), null);

        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.Identify(Aria, Me);
        people.Identify(Bela, Me);
        Check.Equal("Kennung: nur eine je Nachricht", people.Find("Aria Wind", "Shiva", Shiva), Aria);
    }

    private static void FindsWithoutWorld()
    {
        var people = new PersonDirectory();
        people.Wrote("Aria Wind", "Shiva", Shiva);
        people.Identify(Aria, Me);

        Check.Equal("Ohne Welt: eindeutig", people.Find("Aria Wind", null, 0), Aria);
        Check.Equal("Ohne Weltnummer: Name der Welt passt", people.Find("Aria Wind", "Shiva", 0), Aria);
        Check.Equal("Ohne Weltnummer: Name der Welt passt nicht", people.Find("Aria Wind", "Odin", 0), null);

        people.Wrote("Aria Wind", "Odin", Odin);
        people.Identify(Bela, Me);
        Check.Equal("Ohne Welt: zwei heißen so", people.Find("Aria Wind", null, 0), null);
        Check.Equal("Ohne Weltnummer: der Name der Welt entscheidet", people.Find("Aria Wind", "Odin", 0), Bela);
    }

    private static void Reports()
    {
        var time = new DateTime(2026, 12, 31, 14, 3, 0, DateTimeKind.Local);
        var entry = new ChatEntry(1, time, XivChatType.Shout, "Aria Wind", "Shiva", "Gil zu verkaufen")
        {
            SenderWorldId = Shiva,
        };
        var player = ChatLinks.SenderOf(entry)!;
        var channel = ChatChannels.LabelOf(ChatChannels.KindOf(XivChatType.Shout));

        Check.Equal("Melden: nur die Person", ReportText.For(player, null), "Aria Wind@Shiva");
        Check.Equal("Melden: ohne Welt", ReportText.For(player with { World = null }, null), "Aria Wind");
        Check.Equal(
            "Melden: mit Nachricht",
            ReportText.For(player, entry),
            $"Aria Wind@Shiva\n2026-12-31 14:03 {time:zzz} [{channel}] Aria Wind (Shiva): Gil zu verkaufen");

        // Gemeldet wird, wer angeklickt wurde, auch wenn jemand anderes geschrieben hat.
        var other = new PlayerLink(0, 9, "Bela Stein", "Odin", Odin);
        Check.True(
            "Melden: jemand, der nur erwähnt wird",
            ReportText.For(other, entry) is var text && text.StartsWith("Bela Stein@Odin\n") && text.Contains("] Aria Wind (Shiva): "));
    }
}
