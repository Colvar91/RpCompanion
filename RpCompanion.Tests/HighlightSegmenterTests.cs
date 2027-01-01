using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>RP-Farben: wörtliche Rede in Emotes, Handlungen in gesprochenem Text.</summary>
public static class HighlightSegmenterTests
{
    public static void Run()
    {
        Speech();
        Actions();
        Input();
        WithoutMarkers();
    }

    private static void WithoutMarkers()
    {
        static void Case(string name, IReadOnlyList<TextSegment> segments, string expected) =>
            Check.Equal($"Ohne Zeichen: {name}", Show(HighlightSegmenter.WithoutMarkers(segments, HighlightSegmenter.AllMarks.ToHashSet())), expected);

        Case("Stern", HighlightSegmenter.Actions("Hallo *winkt* du"), "-Hallo |+winkt|- du");
        Case("Doppelstern", HighlightSegmenter.Actions("**nickt** ja"), "+nickt|- ja");
        Case("spitz", HighlightSegmenter.Actions("Ja <seufzt> gut"), "-Ja |+seufzt|- gut");
        Case("eckig", HighlightSegmenter.Actions("Ja [winkt] gut"), "-Ja |+winkt|- gut");
        Case("Rede", HighlightSegmenter.Speech("nickt. \"Hallo!\" Dann"), "-nickt. |+Hallo!|- Dann");
        Case("Rede offen", HighlightSegmenter.Speech("nickt. \"Hallo"), "-nickt. |+Hallo");
        Case("Rede deutsch", HighlightSegmenter.Speech("„Hallo“ sagt sie"), "+Hallo|- sagt sie");
        Case("normaler Text bleibt", HighlightSegmenter.Actions("2 * 3 = 6"), "-2 * 3 = 6");
        Case("Link bleibt", [new TextSegment("[Schwert]", true, Link: 1)], "+[Schwert]");
        Case("Herz in eckigen", HighlightSegmenter.Actions("Ja [<3] gut"), "-Ja |+<3|- gut");

        // Nur das gewählte Zeichen verschwindet, auch wenn ein anderes direkt daneben steht.
        static string Only(RpMark mark, string text) =>
            Show(HighlightSegmenter.WithoutMarkers(HighlightSegmenter.Actions(text), new HashSet<RpMark> { mark }));
        Check.Equal("Ohne Zeichen: nur spitze", Only(RpMark.Angle, "<[winkt]>"), "+[winkt]");
        Check.Equal("Ohne Zeichen: nur eckige", Only(RpMark.Square, "[<winkt>]"), "+<winkt>");
    }

    // "+" markiert hervorgehobene Teile, "-" normale.
    private static string Show(IEnumerable<TextSegment> segments) =>
        string.Join("|", segments.Select(s => (s.IsHighlighted ? "+" : "-") + s.Text));

    private static void Speech()
    {
        static void Case(string name, string text, string expected) =>
            Check.Equal($"Rede: {name}", Show(HighlightSegmenter.Speech(text)), expected);

        Case("gerade", "winkt. \"Hallo!\" Dann geht es.", "-winkt. |+\"Hallo!\"|- Dann geht es.");
        Case("deutsch", "ruft „Halt!“ laut", "-ruft |+„Halt!“|- laut");
        Case("englisch", "“Hi” kommt es", "+“Hi”|- kommt es");
        Case("Guillemets", "»Ja« und «Nein»", "+»Ja«|- und |+«Nein»");
        Case("offen", "flüstert \"und dann", "-flüstert |+\"und dann");
        Case("Apostroph", "hebt Tom's Hut", "-hebt Tom's Hut");
        Case("alleinstehendes Zeichen", "» geht weiter »", "-» geht weiter »");
        Case("leer", "", "");
    }

    private static void Actions()
    {
        static void Case(string name, string text, string expected) =>
            Check.Equal($"Handlung: {name}", Show(HighlightSegmenter.Actions(text)), expected);

        Case("Stern", "Hallo *winkt* du", "-Hallo |+*winkt*|- du");
        Case("Doppelstern", "**nickt** ja", "+**nickt**|- ja");
        Case("Klammern", "Ja <seufzt tief> gut", "-Ja |+<seufzt tief>|- gut");
        Case("beides", "*a* b <c>", "+*a*|- b |+<c>");
        Case("Herz", "<3 dich <nickt>", "-<3 dich |+<nickt>");
        Case("Korrektur", "*meine ich *lacht*", "-*meine ich |+*lacht*");
        Case("Rechnung", "2 * 3 * 4", "-2 * 3 * 4");
        Case("offen", "*nickt", "-*nickt");
        Case("leere Zeichen", "** <>", "-** <>");
        Case("Gesicht", ">_< oh", "->_< oh");
        Case("eckig", "Ja [winkt dir zu] gut", "-Ja |+[winkt dir zu]|- gut");
        Case("eckig offen", "[winkt", "-[winkt");
        Case("eckig mit Leerzeichen", "[ winkt]", "-[ winkt]");
        Case("eckig leer", "[] da", "-[] da");
        Case("eckig verschachtelt", "[a [b] c", "-[a |+[b]|- c");
        Case("alles", "*a* <b> [c]", "+*a*|- |+<b>|- |+[c]");

        var random = new Random(2);
        const string alphabet = "ab * <> [] ";
        for (var n = 0; n < 5000; n++)
        {
            var text = new string(Enumerable.Range(0, random.Next(0, 30))
                .Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
            Check.Equal(
                "Handlung: kein Zeichen verloren",
                string.Concat(HighlightSegmenter.Actions(text).Select(s => s.Text)),
                text);
        }
    }

    private static void Input()
    {
        static void Case(string name, string text, bool emoteTab, bool isEmote, string expected)
        {
            var result = HighlightSegmenter.Input(text, emoteTab);
            Check.Equal($"Eingabe: {name}, Emote", result.IsEmote, isEmote);
            Check.Equal($"Eingabe: {name}", Show(result.Segments), expected);
        }

        Case("/em", "/em winkt \"Hi\"", false, true, "-/em |-winkt |+\"Hi\"");
        Case("/me groß", "/ME \"Hi", false, true, "-/ME |+\"Hi");
        Case("/s", "/s Ja *nickt*", false, false, "-/s Ja |+*nickt*");
        Case("ohne Leerzeichen", "/em", false, false, "-/em");
        Case("leer", "", false, false, "");
        Case("Emote-Tab", "ruft \"Ja\"", true, true, "-ruft |+\"Ja\"");
        Case("Emote-Tab mit Befehl", "/p hi", true, false, "-/p hi");
    }
}
