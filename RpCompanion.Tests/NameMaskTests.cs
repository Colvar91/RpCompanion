using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Namen für Screenshots verbergen, ohne Text oder Links zu zerbrechen.</summary>
public static class NameMaskTests
{
    public static void Run()
    {
        SenderAndText();
        LinksStayInPlace();
        CarefulWithWords();
        ManyPeople();
        OffChangesNothing();
        OwnAbbreviated();
        OtherLinksStay();
        CopyKeepsNamesHidden();
    }

    private static void CopyKeepsNamesHidden()
    {
        var mask = Mask();
        var entry = Say("Bo Stone", "Hallo Aria, Bo Stone ist da.");
        Check.Equal("Maske: eigener Name im ersten Beitrag", mask.Apply(entry, true).Text, "Hallo Aria, Person A ist da.");
        Check.Equal("Kopieren: Decknamen statt echter Namen", mask.TextToCopy(entry, true), "Hallo Aria, Person A ist da.");

        mask.Enabled = false;
        Check.Equal("Kopieren: ohne Maske unverändert", mask.TextToCopy(entry, true), "Hallo Aria, Bo Stone ist da.");

        // Das Spiel klebt die Welt an den Namen; kopiert wird, was dasteht.
        var emote = new ChatEntry(3, DateTime.Now, XivChatType.StandardEmote, "Bo Stone", "Odin", "Bo StoneOdin winkt.")
        {
            Links = [new PlayerLink(0, 8, "Bo Stone", "Odin", 66)],
        };
        Check.Equal("Kopieren: Welt in Klammern", mask.TextToCopy(emote, true), "Bo Stone (Odin) winkt.");
        Check.Equal("Kopieren: ohne Welten", mask.TextToCopy(emote, false), "Bo Stone winkt.");

        // Ein Name, der gerade erst als der eigene erkannt wird, bekommt keinen Decknamen.
        var late = new NameMask(() => "Person") { Enabled = true };
        late.OwnName = "Aria Wind";
        Check.Equal("Maske: eigener Name ohne Decknamen", late.Name("Aria Wind"), "Aria Wind");
    }

    private static void OwnAbbreviated()
    {
        var mask = Mask();
        Check.Equal("Maske: eigener Name abgekürzt bleibt", mask.Name("A. Wind"), "A. Wind");
        Check.Equal("Maske: eigener Name abgekürzt im Absender", mask.Apply(Say("Aria W.", "hallo"), true).SenderName, "Aria W.");
    }

    private static void OtherLinksStay()
    {
        var mask = Mask();
        mask.Apply(Say("Ira Wood", "o/"), true);

        // "Wood" steckt im Gegenstandsnamen; der Link muss bleiben, wie er ist.
        const string text = "Schau: Wood Spear. Wood kommt gleich.";
        var masked = mask.Apply(Say("Cem Hart", text) with { Links = [new ItemLink(7, 10, 1234, false)] }, true);
        var item = masked.Links.OfType<ItemLink>().Single();
        Check.Equal("Maske: Gegenstandslink unberührt", masked.Text.Substring(item.Start, item.Length), "Wood Spear");
        Check.Equal("Maske: außerhalb trotzdem ersetzt", masked.Text, "Schau: Wood Spear. Person A kommt gleich.");
    }

    private static NameMask Mask()
    {
        var mask = new NameMask(() => "Person") { Enabled = true, OwnName = "Aria Wind" };
        return mask;
    }

    private static ChatEntry Say(string sender, string text, string? world = "Odin") =>
        new(1, DateTime.Now, XivChatType.Say, sender, world, text) { SenderWorldId = 66 };

    private static void SenderAndText()
    {
        var mask = Mask();
        var bo = mask.Apply(Say("Bo Stone", "Hallo Aria, wo ist Cem?"), showWorld: true);
        Check.Equal("Maske: Absender", bo.SenderName, "Person A");
        Check.True("Maske: Welt fällt weg", bo.SenderWorld is null);
        Check.Equal("Maske: eigener Vorname bleibt", bo.Text, "Hallo Aria, wo ist Cem?");

        mask.Apply(Say("Cem Hart", "Hier!"), showWorld: true);
        var again = mask.Apply(Say("Bo Stone", "Hallo Aria, wo ist Cem? Bo sucht dich."), showWorld: true);
        Check.Equal("Maske: Namen im Text", again.Text, "Hallo Aria, wo ist Person B? Person A sucht dich.");

        var mine = mask.Apply(Say("Aria Wind", "Ich bin's.", "Shiva"), showWorld: true);
        Check.True("Maske: eigener Name samt Welt bleibt", mine.SenderName == "Aria Wind" && mine.SenderWorld == "Shiva");

        var system = new ChatEntry(2, DateTime.Now, XivChatType.SystemMessage, "", null, "Bo Stone ist online.");
        Check.Equal("Maske: auch in Systemmeldungen", mask.Apply(system, true).Text, "Person A ist online.");
    }

    private static void LinksStayInPlace()
    {
        var mask = Mask();
        // Der Deckname ist länger als der Name: Alles dahinter muss mitrücken.
        const string text = "Bo Hart zeigt dir Eisenerz.";
        var entry = Say("Cem Vale", text) with
        {
            Links = [new PlayerLink(0, 7, "Bo Hart", "Odin", 66), new ItemLink(18, 8, 5111, false)],
        };

        var masked = mask.Apply(entry, showWorld: true);
        var item = masked.Links.OfType<ItemLink>().Single();
        var player = masked.Links.OfType<PlayerLink>().Single();

        Check.Equal("Maske: Text mit Link", masked.Text, "Person A zeigt dir Eisenerz.");
        Check.Equal("Maske: Gegenstand bleibt an seiner Stelle", masked.Text.Substring(item.Start, item.Length), "Eisenerz");
        Check.Equal("Maske: Namenslink zeigt den Decknamen", masked.Text.Substring(player.Start, player.Length), "Person A");
        Check.Equal("Maske: Link führt zur echten Person", player.Name, "Bo Hart");
    }

    private static void CarefulWithWords()
    {
        var mask = Mask();
        mask.Apply(Say("Bob Stone", "o/"), true);
        var masked = mask.Apply(Say("Cem Hart", "Bobby und Bobs Hut, Bob's Stab, Bob!"), true);
        Check.Equal("Maske: nur ganze Wörter, auch im Genitiv", masked.Text, "Bobby und Person A's Hut, Person A's Stab, Person A!");

        // Zwei Personen mit gleichem Vornamen: Wer gemeint ist, bleibt offen, lesbar ist der Name nicht.
        mask.Apply(Say("Bob Hill", "hey"), true);
        var ambiguous = mask.Apply(Say("Cem Hart", "Bob, Stone, Hill!"), true);
        Check.Equal("Maske: mehrdeutiger Vorname", ambiguous.Text, "Person, Person A, Person C!");
        Check.Equal(
            "Maske: mehrdeutiger Vorname im Genitiv", mask.Apply(Say("Cem Hart", "Bobs Hut"), true).Text, "Person's Hut");
        Check.Equal(
            "Maske: voller Name bleibt eindeutig", mask.Apply(Say("Cem Hart", "Bob Hill und Bob Stone"), true).Text,
            "Person C und Person A");

        // Kurze Namen dürfen keine normalen Wörter treffen.
        mask.Apply(Say("Al Frost", "hm"), true);
        Check.Equal(
            "Maske: kurzer Name im Genitiv", mask.Apply(Say("Cem Hart", "Als Al kam, lag dort Frosts Hut."), true).Text,
            "Als Person D kam, lag dort Person D's Hut.");

        // Japanisch kommt ohne Leerzeichen aus.
        Check.Equal(
            "Maske: direkt neben Japanisch", mask.Apply(Say("Cem Hart", "Al Frostさん、こんばんは。隣はStoneさん"), true).Text,
            "Person Dさん、こんばんは。隣はPerson Aさん");
    }

    private static void ManyPeople()
    {
        var mask = Mask();
        for (var i = 0; i < 27; i++)
            mask.Name($"Name{i} Test");

        Check.Equal("Maske: nach Z geht es mit AA weiter", mask.Name("Name26 Test"), "Person AA");
        Check.Equal("Maske: immer derselbe Deckname", mask.Name("Name0 Test"), "Person A");
    }

    private static void OffChangesNothing()
    {
        var mask = new NameMask(() => "Person") { OwnName = "Aria Wind" };
        var entry = Say("Bo Stone", "Hallo Cem");
        var shown = mask.Apply(entry, true);
        Check.True("Maske aus: alles wie gehabt", shown.SenderName == "Bo Stone" && shown.Text == "Hallo Cem" && shown.SenderWorld == "Odin");
        Check.Equal("Maske aus: Name bleibt", mask.Name("Bo Stone"), "Bo Stone");
    }
}
