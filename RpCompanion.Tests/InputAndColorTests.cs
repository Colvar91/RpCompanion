using System.Numerics;
using Dalamud.Game.Text;
using Newtonsoft.Json;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Eingabeverlauf, Einfügen mehrzeiliger Texte und eigene Farben.</summary>
public static class InputAndColorTests
{
    public static void Run()
    {
        History();
        Paste();
        Colors();
        Links();
    }

    private static void Links()
    {
        static bool Highlighted(string text) => HighlightSegmenter.Actions(text).Any(segment => segment.IsHighlighted);

        Check.True("Link: <item> ist keine Handlung", !Highlighted("Schau mal: <item> schön, oder?"));
        Check.True("Link: <flag> und <t> auch nicht", !Highlighted("Treffen bei <flag>, <t> <se.3>"));
        Check.True("Link: echte Handlung bleibt", Highlighted("<item> <lächelt>"));
        Check.Equal("Link: an leeren Entwurf", GamePlaceholders.Append("", "<item>"), "<item>");
        Check.Equal("Link: mit Abstand", GamePlaceholders.Append("Schau:", "<item>"), "Schau: <item>");
        Check.Equal("Link: Abstand nicht doppelt", GamePlaceholders.Append("Schau: ", "<item>"), "Schau: <item>");
    }

    private static void History()
    {
        var history = new InputHistory(capacity: 3);
        Check.Equal("Verlauf: leer", history.Older("x"), null);

        history.Add("eins");
        history.Add("zwei");
        history.Add("  ");

        Check.Equal("Verlauf: zuletzt Gesendetes", history.Older("Entwurf"), "zwei");
        Check.Equal("Verlauf: davor", history.Older("zwei"), "eins");
        Check.Equal("Verlauf: Anfang erreicht", history.Older("eins"), null);
        Check.Equal("Verlauf: vorwärts", history.Newer(), "zwei");
        Check.Equal("Verlauf: Entwurf zurück", history.Newer(), "Entwurf");
        Check.Equal("Verlauf: am Ende", history.Newer(), null);

        history.Add("eins"); // rückt ans Ende
        history.Add("drei");
        history.Add("vier"); // "zwei" fällt heraus
        Check.Equal("Verlauf: neuestes", history.Older(""), "vier");
        Check.Equal("Verlauf: zweites", history.Older(""), "drei");
        Check.Equal("Verlauf: ohne Doppelte", history.Older(""), "eins");
        Check.Equal("Verlauf: begrenzt", history.Older(""), null);

        history.Clear();
        Check.Equal("Verlauf: geleert", history.Older(""), null);

        // Jedes Gespräch hat seinen eigenen Verlauf und merkt sich dort auch den Entwurf.
        const string Unknown = "/tell Bo Stone", Known = "/tell Bo Stone@Odin";
        history.Add("laut");
        history.Add("leise", Unknown);
        Check.Equal("Verlauf: Privates bleibt im Gespräch", history.Older("offen"), "laut");
        Check.Equal("Verlauf: Offenes bleibt im Chat", history.Older("privat", Unknown), "leise");
        Check.Equal("Verlauf: Entwurf im Chat", history.Newer(), "offen");
        Check.Equal("Verlauf: fremdes Gespräch ist leer", history.Older("", "/tell Kim Lee"), null);

        history.Rename(Unknown, Known);
        Check.Equal("Verlauf: Entwurf übersteht neuen Namen", history.Newer(Known), "privat");
        Check.Equal("Verlauf: alter Name ist leer", history.Older("", Unknown), null);
        history.Add("neu", Known);
        history.Add("alt", Unknown);
        history.Add("leise", Unknown);
        history.Rename(Unknown, Known);
        Check.Equal("Verlauf: zusammengelegt", string.Join("|", Enumerable.Range(0, 4).Select(_ => history.Older("", Known))), "neu|leise|alt|");
        history.Add("ganz alt", Unknown);
        history.Rename(Unknown, Known);
        Check.Equal("Verlauf: bleibt begrenzt", string.Join("|", Enumerable.Range(0, 4).Select(_ => history.Older("", Known))), "neu|leise|alt|");
    }

    private static void Paste()
    {
        Check.Equal("Einfügen: Windows-Umbruch", PasteText.Flatten("Ende.\r\nAnfang"), "Ende. Anfang");
        Check.Equal("Einfügen: Absätze", PasteText.Flatten("a \n\n\n b\n"), "a b");
        Check.Equal("Einfügen: einzeilig bleibt", PasteText.Flatten("a  b"), "a  b");
        Check.Equal("Einfügen: Tabulator trennt", PasteText.Flatten("eins\tzwei"), "eins zwei");
        Check.Equal("Einfügen: geschütztes Leerzeichen", PasteText.Flatten("20\u00A0Gil"), "20 Gil");
        Check.Equal("Einfügen: Emoji zwischen Wörtern", PasteText.Flatten("Hallo \U0001F600 Welt"), "Hallo Welt");
        Check.Equal("Einfügen: Emoji klebt nichts zusammen", PasteText.Flatten("Hallo\U0001F600Welt"), "Hallo Welt");
        Check.Equal("Einfügen: Emoji am Ende", PasteText.Flatten("Hallo \U0001F44D\U0001F3FD"), "Hallo");
        Check.Equal("Einfügen: nur Emojis", PasteText.Flatten("\U0001F468\u200D\U0001F469\u200D\U0001F467"), string.Empty);
        Check.Equal("Einfügen: weiches Trennzeichen", PasteText.Flatten("Taver\u00ADne"), "Taverne");
        Check.Equal("Einfügen: kein Zeichen neben einem Akzent", PasteText.Flatten("a\u0301\uFFFE b\uFFFF\uFDD0"), "\u00E1 b");
        Check.Equal("Einfügen: eine halbe Hälfte neben einem Akzent", PasteText.Flatten("e\u0301\uD800"), "\u00E9");
        Check.Equal("Normalisieren: Kaputtes bleibt", "a\u0301\uD800".NormalizedTo(System.Text.NormalizationForm.FormC), "a\u0301\uD800");
        Check.Equal("Einfügen: Zeichen ohne Breite", PasteText.Flatten("Ta\u200Bver\uFEFFne"), "Taverne");
        Check.Equal("Einfügen: einzelne Pünktchen", PasteText.Flatten("La\u0308cheln"), "Lächeln");
        Check.Equal("Einfügen: Japanisch bleibt", PasteText.Flatten("こんにちは、世界！"), "こんにちは、世界！");
        Check.Equal("Einfügen: Zeichen des Spiels bleiben", PasteText.Flatten("\uE0BBHallo „Welt“ – …"), "\uE0BBHallo „Welt“ – …");

        Check.Equal("Abgelehnt: nichts", RefusedCharacters.Between("Hallo", "Hallo").Count, 0);
        Check.Equal("Abgelehnt: jedes einmal", string.Join("|", RefusedCharacters.Between("a★b☆c★", "abc")), "★|☆");
        Check.Equal("Abgelehnt: auch am Anfang und Ende", string.Join("|", RefusedCharacters.Between("★a☆", "a")), "★|☆");
        Check.Equal("Abgelehnt: Unsichtbares mit Nummer", RefusedCharacters.Describe(["★", "\u200B"]), "★  U+200B");
        Check.True("Abgelehnt: höchstens fünf", RefusedCharacters.Describe(["1", "2", "3", "4", "5", "6"]).EndsWith("5 …", StringComparison.Ordinal));
        Check.True("Abgelehnt: ersetzt statt entfernt", RefusedCharacters.Between("a★", "a=").Count > 0);
    }

    private static void Colors()
    {
        var chosen = new Dictionary<ChatColor, Vector4>();
        Check.Equal("Farbe: Vorgabe", ChatPalette.Resolve(chosen, ChatColor.Emote), ChatPalette.Default(ChatColor.Emote));
        chosen[ChatColor.Emote] = new Vector4(0.1f, 0.2f, 0.3f, 1f);
        Check.Equal("Farbe: gewählt", ChatPalette.Resolve(chosen, ChatColor.Emote), new Vector4(0.1f, 0.2f, 0.3f, 1f));

        Check.Equal("Farbe: Sagen", ChatPalette.KeyFor(XivChatType.Say), ChatColor.Speech);
        Check.Equal("Farbe: Spiel-Emote", ChatPalette.KeyFor(XivChatType.StandardEmote), ChatColor.GameEmote);
        Check.Equal("Farbe: Allianz", ChatPalette.KeyFor(XivChatType.Alliance), ChatColor.Alliance);
        Check.Equal("Farbe: Kontaktkreis", ChatPalette.KeyFor(XivChatType.CrossLinkShell4), ChatColor.Cwls4);
        Check.Equal("Farbe: Kampflog hat eigene Farben", ChatPalette.KeyFor((XivChatType)41), ChatColor.Damage);

        // Speichern und Laden wie in Dalamud.
        var settings = new JsonSerializerSettings
        {
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
            TypeNameHandling = TypeNameHandling.Objects,
        };
        var configuration = new Configuration();
        configuration.Colors[ChatColor.Tell] = new Vector4(0.5f, 0.25f, 0.75f, 1f);
        var json = JsonConvert.SerializeObject(configuration, Formatting.Indented, settings);
        var loaded = JsonConvert.DeserializeObject<Configuration>(json, settings)!;

        Check.Equal("Farbe: Anzahl nach Laden", loaded.Colors.Count, 1);
        Check.Equal("Farbe: Wert nach Laden", loaded.Colors[ChatColor.Tell], new Vector4(0.5f, 0.25f, 0.75f, 1f));
    }
}
