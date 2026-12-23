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
        Check.True("Link: erkannt", GamePlaceholders.ContainsLink("hier <Item>"));
        Check.True("Link: normaler Text nicht", !GamePlaceholders.ContainsLink("hallo <winkt>"));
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
