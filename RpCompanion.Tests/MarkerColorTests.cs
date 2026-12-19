using System.Numerics;
using Newtonsoft.Json;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Eigene Farbe je RP-Zeichen und RP-Farben je Tab.</summary>
public static class MarkerColorTests
{
    public static void Run()
    {
        Marks();
        Palette();
        Layout();
        PerTab();
    }

    private static string Show(IEnumerable<TextSegment> segments) =>
        string.Join("|", segments.Select(s => $"{(s.IsHighlighted ? "+" : "-")}{s.Mark}:{s.Text}"));

    private static void Marks()
    {
        Check.Equal(
            "Zeichen: Handlungen",
            Show(HighlightSegmenter.Actions("a *b* <c> [d]")),
            "-None:a |+Star:*b*|-None: |+Angle:<c>|-None: |+Square:[d]");
        Check.Equal(
            "Zeichen: Rede im Emote",
            Show(HighlightSegmenter.Speech("nickt. \"Ja.\" Dann")),
            "-None:nickt. |+Quote:\"Ja.\"|-None: Dann");
        Check.Equal(
            "Zeichen: ausgeblendet behält die Art",
            Show(HighlightSegmenter.WithoutMarkers(HighlightSegmenter.Actions("[winkt]"), new HashSet<RpMark> { RpMark.Square })),
            "+Square:winkt");
    }

    private static void Palette()
    {
        var none = new Dictionary<ChatColor, Vector4>();
        Check.Equal("Zeichenfarbe: Sternchen wie Emote", ChatPalette.Resolve(none, ChatColor.MarkerStar),
            ChatPalette.Default(ChatColor.Emote));
        Check.Equal("Zeichenfarbe: Rede wie Sagen", ChatPalette.Resolve(none, ChatColor.MarkerQuote),
            ChatPalette.Default(ChatColor.Speech));

        var red = new Vector4(1, 0, 0, 1);
        var gray = new Vector4(0.6f, 0.6f, 0.6f, 1);
        var chosen = new Dictionary<ChatColor, Vector4> { [ChatColor.Emote] = red, [ChatColor.MarkerSquare] = gray };
        Check.Equal("Zeichenfarbe: folgt geändertem Emote", ChatPalette.Resolve(chosen, ChatColor.MarkerAngle), red);
        Check.Equal("Zeichenfarbe: eigene Wahl gilt", ChatPalette.Resolve(chosen, ChatColor.MarkerSquare), gray);
        Check.Equal("Zeichenfarbe: Art zu Farbe", ChatPalette.ForMark(RpMark.Square), ChatColor.MarkerSquare);
        Check.Equal("Zeichenfarbe: ohne Zeichen keine", ChatPalette.ForMark(RpMark.None), null);
    }

    private static void Layout()
    {
        var runs = TextLayout.Wrap(HighlightSegmenter.Actions("*a*[b]"), 1000, text => text.Length * 7f);
        Check.Equal("Umbruch: Arten bleiben getrennt", string.Join("|", runs.Select(r => $"{r.Mark}:{r.Text}")),
            "Star:*a*|Square:[b]");
    }

    private static void PerTab()
    {
        var plain = HighlightSegmenter.Input("Hallo *winkt*", colors: false);
        Check.Equal("Tab ohne RP-Farben: ein Stück", Show(plain.Segments), "-None:Hallo *winkt*");
        Check.True("Tab ohne RP-Farben: Emote bleibt Emote", HighlightSegmenter.Input("/em nickt", colors: false).IsEmote);
        Check.True("Tab ohne RP-Farben: Emote-Tab bleibt Emote",
            HighlightSegmenter.Input("nickt", emoteByDefault: true, colors: false).IsEmote);
        Check.True("Tab ohne RP-Farben: Befehl im Emote-Tab nicht", !HighlightSegmenter.Input("/p hi", true, false).IsEmote);

        Check.True("Tab: RP-Farben anfangs an", new ChatTab().RpColors);
        var old = JsonConvert.DeserializeObject<ChatTab>("{\"Name\":\"FC\",\"Channels\":[]}")!;
        Check.True("Tab: gespeicherte Tabs ohne Angabe behalten RP-Farben", old.RpColors);
        var off = JsonConvert.DeserializeObject<ChatTab>(JsonConvert.SerializeObject(new ChatTab { RpColors = false }))!;
        Check.True("Tab: ausgeschaltet bleibt gespeichert", !off.RpColors);
    }
}
