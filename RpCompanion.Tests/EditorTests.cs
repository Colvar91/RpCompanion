using System.Text;
using Dalamud.Game.Text;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Umbruch im Schreibfenster, Ansprache und Textdatei.</summary>
public static class EditorTests
{
    public static void Run()
    {
        Wrapping();
        Mentions();
        Archive();
    }

    private static void Wrapping()
    {
        // Jedes Zeichen ist 1 breit.
        static string Wrap(string text, float width) => SoftWrap.Apply(text, width, t => t.Length);

        Check.Equal("Schreibfenster: bricht um", Wrap("eins zwei drei", 9), "eins zwei\ndrei");
        Check.Equal("Schreibfenster: alter Umbruch verschwindet", Wrap("eins\nzwei drei", 20), "eins zwei drei");
        Check.Equal("Schreibfenster: Eingabetaste am Ende", Wrap("eins\n", 20), "eins ");
        Check.Equal("Schreibfenster: leer", Wrap("", 5), "");

        var random = new Random(2);
        const string alphabet = "ab  \nöx€";
        for (var n = 0; n < 500; n++)
        {
            var text = new string(Enumerable.Range(0, random.Next(0, 50))
                .Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
            var wrapped = Wrap(text, random.Next(1, 15));

            Check.Equal("Schreibfenster: nur Trennzeichen ändern sich",
                wrapped.Replace('\n', ' '), text.Replace('\n', ' '));
            Check.Equal("Schreibfenster: gleiche Bytezahl",
                Encoding.UTF8.GetByteCount(wrapped), Encoding.UTF8.GetByteCount(text));

            // Das Feld selbst hält je Zeichen einen Wert, auch wenn es in UTF-8 mehrere Bytes hat.
            var field = text.Select(c => (ushort)c).ToArray();
            SoftWrap.CopyBreaks(Encoding.UTF8.GetBytes(wrapped), field);
            Check.Equal("Schreibfenster: Umbrüche im Feld an derselben Stelle",
                new string(field.Select(c => (char)c).ToArray()), wrapped);
        }
    }

    private static void Mentions()
    {
        var names = MentionFinder.NamesFor("Aria Wind", " Sturmkind , Al ");

        Check.Equal("Namen", string.Join("|", names), "Aria Wind|Aria|Wind|Sturmkind|Al");
        Check.True("Ansprache: Vorname", MentionFinder.Mentions("Hallo aria!", names));
        Check.True("Ansprache: Genitiv", MentionFinder.Mentions("Arias Hut und Aria's Stab", names));
        Check.True("Ansprache: eigener Zusatzname", MentionFinder.Mentions("*winkt Sturmkind zu*", names));
        Check.True("Ansprache: nicht im Wort", !MentionFinder.Mentions("Eine Arie im Windkanal, Marianne", names));
        Check.True("Ansprache: kurzer Name steckt nicht in \"Als\"", !MentionFinder.Mentions("Als es dunkel wurde", names));

        // Japanisch kommt ohne Leerzeichen aus; der Name kann auch in Kana eingetragen sein.
        var kana = MentionFinder.NamesFor("Aria Wind", "アリア, さくら");
        foreach (var text in new[] { "Ariaさん、こんばんは", "こんばんはAria", "隣のWindさんへ", "アリアさん、元気？", "やあ、さくらさん" })
            Check.True($"Ansprache: {text}", MentionFinder.Mentions(text, kana));

        Check.True("Ansprache: nicht mitten in Katakana", !MentionFinder.Mentions("マリアリアが来た", kana));
    }

    private static void Archive()
    {
        var before = L.Current;
        L.Current = UiLanguage.German;

        var entry = new ChatEntry(1, new DateTime(2026, 1, 2, 13, 5, 0), XivChatType.Say, "Aria Wind", "Shiva", "hallo");
        Check.Equal("Textdatei: Zeile", ChatLine.ForArchive(entry), "[13:05] [Sagen] Aria Wind (Shiva): hallo");
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        foreach (var name in new[] { "th-TH", "ar-SA", "fa-IR", "da-DK" })
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(name);
            Check.Equal($"Textdatei: Name auf {name}", ChatLine.ArchiveFile(entry.Time), "2026-01-02.txt");
            Check.Equal($"Textdatei: Zeile auf {name}", ChatLine.ForArchive(entry), "[13:05] [Sagen] Aria Wind (Shiva): hallo");
        }

        System.Globalization.CultureInfo.CurrentCulture = culture;
        Check.True("Textdatei: Chat ja", ChatLine.BelongsInArchive(XivChatType.CustomEmote));
        Check.True("Textdatei: Kampflog nein", !ChatLine.BelongsInArchive((XivChatType)41));
        Check.True("Kanäle haben Namen",
            Enum.GetValues<ChatChannelKind>().All(kind => ChatChannels.LabelOf(kind).Length > 0));

        L.Current = before;
    }
}
