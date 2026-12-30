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
        OwnNameHidden();
        OtherLinksStay();
        CopyKeepsNamesHidden();
        FollowsLanguage();
    }

    private static void CopyKeepsNamesHidden()
    {
        var mask = Mask();
        var entry = Say("Bo Stone", "Hallo Aria, Bo Stone ist da.");
        Check.Equal("Maske: eigener Name im ersten Beitrag", mask.Apply(entry, true).Text, "Hallo Person A, Person B ist da.");
        Check.Equal("Kopieren: Decknamen statt echter Namen", mask.TextToCopy(entry, true), "Hallo Person A, Person B ist da.");

        mask.Enabled = false;
        Check.Equal("Kopieren: ohne Maske unverändert", mask.TextToCopy(entry, true), "Hallo Aria, Bo Stone ist da.");

        // Das Spiel klebt die Welt an den Namen; kopiert wird, was dasteht.
        var emote = new ChatEntry(3, DateTime.Now, XivChatType.StandardEmote, "Bo Stone", "Odin", "Bo StoneOdin winkt.")
        {
            Links = [new PlayerLink(0, 8, "Bo Stone", "Odin", 66)],
        };
        Check.Equal("Kopieren: Welt in Klammern", mask.TextToCopy(emote, true), "Bo Stone (Odin) winkt.");
        Check.Equal("Kopieren: ohne Welten", mask.TextToCopy(emote, false), "Bo Stone winkt.");

    }

    /// <summary>Wer schon im Chat steht, wechselt mit der Sprache, behält aber seinen Buchstaben.</summary>
    private static void FollowsLanguage()
    {
        var word = "Person";
        var mask = new NameMask(() => word) { Enabled = true, OwnName = "Aria Wind" };
        var entry = Say("Bo Stone", "Hallo Aria, Cem ist da.");
        mask.Name("Bo Hill");
        mask.Name("Cem Hart");
        Check.Equal("Maske: vor dem Sprachwechsel", mask.Apply(entry, true).Text, "Hallo Person A, Person C ist da.");
        Check.Equal("Maske: Absender vor dem Sprachwechsel", mask.Apply(entry, true).SenderName, "Person D");

        word = "Personne";
        var shown = mask.Apply(entry, true);
        Check.Equal("Maske: nach dem Sprachwechsel", shown.Text, "Hallo Personne A, Personne C ist da.");
        Check.Equal("Maske: Absender nach dem Sprachwechsel", shown.SenderName, "Personne D");
        Check.Equal("Maske: Name nach dem Sprachwechsel", mask.Name("Bo Hill"), "Personne B");
        Check.Equal("Maske: eigener Name nach dem Sprachwechsel", mask.Name("Aria Wind"), "Personne A");
        Check.Equal("Maske: mehrdeutig nach dem Sprachwechsel", mask.Apply(Say("Cem Hart", "Bo?"), true).Text, "Personne?");
        Check.True("Maske: bleibt gemerkt", ReferenceEquals(shown, mask.Apply(entry, true)));

        // Zeilen werden mit einem längeren Wort neu gemessen.
        Check.Equal("Maske: Wort für die Zeilenhöhe", mask.Word, "Personne");
        mask.Enabled = false;
        Check.Equal("Maske: kein Wort bei sichtbaren Namen", mask.Word, null);
    }

    private static void OwnNameHidden()
    {
        var mask = Mask();
        Check.Equal("Maske: eigener Name", mask.Name("Aria Wind"), "Person A");
        Check.Equal("Maske: eigener Name abgekürzt", mask.Name("A. Wind"), "Person A");
        Check.Equal("Maske: eigener Name abgekürzt im Absender", mask.Apply(Say("Aria W.", "hallo"), true).SenderName, "Person A");
        Check.Equal(
            "Maske: eigener Name im Text",
            mask.Apply(Say("Bo Stone", "Aria Wind! Arias Hut, Frau Wind? A. Wind und Ariana."), true).Text,
            "Person A! Person A's Hut, Frau Person A? Person A und Ariana.");

        // Das Spiel liefert den eigenen Namen ohne Welt und ohne Link.
        var emote = new ChatEntry(4, DateTime.Now, XivChatType.CustomEmote, "Aria Wind", null, "winkt Bo zu.");
        var shown = mask.Apply(emote, true);
        Check.True("Maske: eigenes Emote", shown is { SenderName: "Person A", Text: "winkt Person B zu." });

        // Teilt jemand den eigenen Nachnamen, ist offen, wer gemeint ist.
        mask.Name("Cem Wind");
        Check.Equal("Maske: geteilter Nachname", mask.Apply(Say("Bo Stone", "Wind, Aria, Cem!"), true).Text, "Person, Person A, Person C!");

        // Steht man schon im Verlauf, bevor der eigene Name bekannt ist, bekommt man trotzdem das A.
        var late = new NameMask(() => "Person") { Enabled = true };
        var early = Say("Aria Wind", "hallo");
        Check.Equal("Maske: noch unbekannt", late.Apply(early, true).SenderName, "Person B");
        late.Name("A. Wind");
        late.Name("Bo Stone");
        late.OwnName = "Aria Wind";
        Check.Equal("Maske: nachträglich erkannt", late.Apply(early, true).SenderName, "Person A");
        Check.Equal("Maske: nachträglich auch abgekürzt", late.Name("A. Wind"), "Person A");
        Check.Equal("Maske: andere behalten ihren Decknamen", late.Name("Bo Stone"), "Person D");

        // Nach dem Ausloggen und mit einem anderen Charakter.
        late.Clear();
        Check.Equal("Maske: nach dem Leeren", late.Name("Aria Wind"), "Person A");
        late.OwnName = "Elise Wind";
        Check.Equal("Maske: neuer Charakter", late.Name("Elise Wind"), "Person A");
        Check.Equal("Maske: der alte ist jetzt jemand anderes", late.Name("Aria Wind"), "Person B");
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
        Check.Equal("Maske: außerhalb trotzdem ersetzt", masked.Text, "Schau: Wood Spear. Person B kommt gleich.");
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
        Check.Equal("Maske: Absender", bo.SenderName, "Person B");
        Check.True("Maske: Welt fällt weg", bo.SenderWorld is null);
        Check.Equal("Maske: eigener Vorname im Text", bo.Text, "Hallo Person A, wo ist Cem?");

        mask.Apply(Say("Cem Hart", "Hier!"), showWorld: true);
        var again = mask.Apply(Say("Bo Stone", "Hallo Aria, wo ist Cem? Bo sucht dich."), showWorld: true);
        Check.Equal("Maske: Namen im Text", again.Text, "Hallo Person A, wo ist Person C? Person B sucht dich.");

        var mine = mask.Apply(Say("Aria Wind", "Ich bin's.", "Shiva"), showWorld: true);
        Check.True("Maske: eigener Name samt Welt verborgen", mine.SenderName == "Person A" && mine.SenderWorld is null);

        var system = new ChatEntry(2, DateTime.Now, XivChatType.SystemMessage, "", null, "Bo Stone ist online.");
        Check.Equal("Maske: auch in Systemmeldungen", mask.Apply(system, true).Text, "Person B ist online.");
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

        Check.Equal("Maske: Text mit Link", masked.Text, "Person B zeigt dir Eisenerz.");
        Check.Equal("Maske: Gegenstand bleibt an seiner Stelle", masked.Text.Substring(item.Start, item.Length), "Eisenerz");
        Check.Equal("Maske: Namenslink zeigt den Decknamen", masked.Text.Substring(player.Start, player.Length), "Person B");
        Check.Equal("Maske: Link führt zur echten Person", player.Name, "Bo Hart");
    }

    private static void CarefulWithWords()
    {
        var mask = Mask();
        mask.Apply(Say("Bob Stone", "o/"), true);
        var masked = mask.Apply(Say("Cem Hart", "Bobby und Bobs Hut, Bob's Stab, Bob!"), true);
        Check.Equal("Maske: nur ganze Wörter, auch im Genitiv", masked.Text, "Bobby und Person B's Hut, Person B's Stab, Person B!");

        // Zwei Personen mit gleichem Vornamen: Wer gemeint ist, bleibt offen, lesbar ist der Name nicht.
        mask.Apply(Say("Bob Hill", "hey"), true);
        var ambiguous = mask.Apply(Say("Cem Hart", "Bob, Stone, Hill!"), true);
        Check.Equal("Maske: mehrdeutiger Vorname", ambiguous.Text, "Person, Person B, Person D!");
        Check.Equal(
            "Maske: mehrdeutiger Vorname im Genitiv", mask.Apply(Say("Cem Hart", "Bobs Hut"), true).Text, "Person's Hut");
        Check.Equal(
            "Maske: voller Name bleibt eindeutig", mask.Apply(Say("Cem Hart", "Bob Hill und Bob Stone"), true).Text,
            "Person D und Person B");

        // Kurze Namen dürfen keine normalen Wörter treffen.
        mask.Apply(Say("Al Frost", "hm"), true);
        Check.Equal(
            "Maske: kurzer Name im Genitiv", mask.Apply(Say("Cem Hart", "Als Al kam, lag dort Frosts Hut."), true).Text,
            "Als Person E kam, lag dort Person E's Hut.");

        // Japanisch kommt ohne Leerzeichen aus.
        Check.Equal(
            "Maske: direkt neben Japanisch", mask.Apply(Say("Cem Hart", "Al Frostさん、こんばんは。隣はStoneさん"), true).Text,
            "Person Eさん、こんばんは。隣はPerson Bさん");
    }

    private static void ManyPeople()
    {
        var mask = Mask();
        for (var i = 0; i < 27; i++)
            mask.Name($"Name{i} Test");

        Check.Equal("Maske: bis Z", mask.Name("Name24 Test"), "Person Z");
        Check.Equal("Maske: nach Z geht es mit AA weiter", mask.Name("Name25 Test"), "Person AA");
        Check.Equal("Maske: immer derselbe Deckname", mask.Name("Name0 Test"), "Person B");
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
