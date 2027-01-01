using System.Globalization;
using System.Numerics;
using RpCompanion.Models;
using RpCompanion.Windows;
using RpCompanion.Windows.Settings;

namespace RpCompanion.Tests;

/// <summary>Das Einstellungsfenster: Suche, Übergänge, Zahlen am Regler und die Farbseite.</summary>
public static class SettingsWindowTests
{
    public static void Run()
    {
        Search();
        Steps();
        Entrances();
        Reduced();
        Numbers();
        Colors();
        FollowingColors();
        FixedSize();
    }

    private static void Search()
    {
        Check.True("Suche: leer passt immer", SettingsSearch.Matches("  ", "Zeitstempel"));
        Check.True("Suche: mitten im Wort", SettingsSearch.Matches("stempel", "Zeitstempel anzeigen"));
        Check.True("Suche: Groß und klein egal", SettingsSearch.Matches("ZEIT", "Zeitstempel anzeigen"));
        Check.True("Suche: ohne Umlaut", SettingsSearch.Matches("ubersetz", "Übersetzbare Begriffe"));
        Check.True("Suche: ohne Akzent", SettingsSearch.Matches("reglage", "Réglages"));
        Check.True("Suche: Kana egal", SettingsSearch.Matches("ふぉんと", "フォント"));
        Check.True("Suche: Wörter über mehrere Texte", SettingsSearch.Matches("ton spiel", "Ton bei Ansprache", "Töne des Spiels"));
        Check.True("Suche: jedes Wort muss vorkommen", !SettingsSearch.Matches("ton farbe", "Ton bei Ansprache", "Töne des Spiels"));
        Check.True("Suche: fehlende Erklärung", SettingsSearch.Matches("ton", null, "Ton"));
        Check.True("Suche: gar kein Text", !SettingsSearch.Matches("ton"));
        Check.True("Suche: Sonderzeichen sind nur Text", !SettingsSearch.Matches("(.*", "Ton"));
    }

    private static void Steps()
    {
        // Nähert sich an, schießt nicht über und kommt an.
        var value = 0f;
        var frames = 0;
        while (value != 1f && frames < 1000)
        {
            var next = Motion.Step(value, 1f, 1 / 60f, 14f);
            Check.True("Übergang: immer weiter, nie darüber hinaus", next > value && next <= 1f);
            value = next;
            frames++;
        }

        Check.True("Übergang: nach einer halben Sekunde da", frames is > 10 and < 35);
        Check.Equal("Übergang: am Ziel bleibt er stehen", Motion.Step(1f, 1f, 1 / 60f, 14f), 1f);
        Check.Equal("Übergang: ohne Zeit keine Bewegung", Motion.Step(0f, 1f, 0f, 14f), 0f);

        // Zwei halbe Bilder bringen so weit wie ein ganzes.
        var halves = Motion.Step(Motion.Step(0f, 1f, 1 / 120f, 14f), 1f, 1 / 120f, 14f);
        Check.True("Übergang: unabhängig von der Bildrate", MathF.Abs(halves - Motion.Step(0f, 1f, 1 / 60f, 14f)) < 0.0001f);
        Check.True("Übergang: nach einem Ruckler springt nichts", Motion.Step(0f, 1f, 5f, 14f) < 0.6f);
    }

    private static void Entrances()
    {
        Check.Equal("Auftritt: vorher", Motion.EaseOut(-1f), 0f);
        Check.Equal("Auftritt: Beginn", Motion.EaseOut(0f), 0f);
        Check.Equal("Auftritt: Ende", Motion.EaseOut(1f), 1f);
        Check.Equal("Auftritt: danach", Motion.EaseOut(9f), 1f);
        Check.True("Auftritt: läuft sanft aus", Motion.EaseOut(0.5f) > 0.8f);
    }

    private static void Reduced()
    {
        var still = new Motion(() => true);
        Check.Equal("Reduzierte Bewegung: gleich am Ziel", still.To(1, 0f), 0f);
        Check.Equal("Reduzierte Bewegung: auch danach", still.To(1, 1f), 1f);
        Check.Equal("Reduzierte Bewegung: kein Auftritt", still.Entrance(-1f, 1f), 1f);
    }

    private static void Numbers()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Check.Equal("Regler: ganze Zahl", SettingsUi.Format("%d px", 16), "16 px");
        Check.Equal("Regler: Prozent", SettingsUi.Format("%.0f %%", 89.6f), "90 %");
        Check.Equal("Regler: Sekunden", SettingsUi.Format("%.1f s", 2f), "2.0 s");
        CultureInfo.CurrentCulture = before;
    }

    private static void Colors()
    {
        var shown = ColorsPage.Shown.ToList();
        Check.Equal("Farbseite: keine doppelt", shown.Distinct().Count(), shown.Count);
        foreach (var color in Enum.GetValues<ChatColor>())
            Check.True($"Farbseite: {color} ist einstellbar", shown.Contains(color));

        // Die Punkte an den Kanälen zeigen dieselbe Farbe wie der Chat.
        Check.Equal("Kanalfarbe: Sagen", ChatPalette.ForChannel(ChatChannelKind.Say), ChatColor.Speech);
        Check.Equal("Kanalfarbe: Flüstern", ChatPalette.ForChannel(ChatChannelKind.Tell), ChatColor.Tell);
        Check.Equal("Kanalfarbe: Kontaktkreis", ChatPalette.ForChannel(ChatChannelKind.Ls8), ChatColor.Ls8);
        Check.Equal("Kanalfarbe: weltübergreifend", ChatPalette.ForChannel(ChatChannelKind.Cwls1), ChatColor.Cwls1);

        // Jeder Kanal hat eine eigene Farbe, keine zwei teilen sich eine.
        var kinds = Enum.GetValues<ChatChannelKind>();
        Check.Equal("Kanalfarbe: je Kanal eine", kinds.Select(ChatPalette.ForChannel).Distinct().Count(), kinds.Length);
        foreach (var kind in kinds)
            Check.True($"Kanalfarbe: {kind} ist einstellbar", shown.Contains(ChatPalette.ForChannel(kind)));
    }

    private static void FollowingColors()
    {
        var red = new Vector4(1f, 0f, 0f, 1f);
        var blue = new Vector4(0f, 0f, 1f, 1f);

        // Wer nichts gewählt hat, sieht die Gespräche wie bisher.
        foreach (var (color, before) in new[]
        {
            (ChatColor.GameEmote, ChatColor.Emote), (ChatColor.Alliance, ChatColor.Party), (ChatColor.PvpTeam, ChatColor.Party),
            (ChatColor.NoviceNetwork, ChatColor.Linkshell), (ChatColor.Ls3, ChatColor.Linkshell), (ChatColor.Cwls8, ChatColor.Linkshell),
            (ChatColor.Echo, ChatColor.System), (ChatColor.MarkerStar, ChatColor.Emote), (ChatColor.MarkerQuote, ChatColor.Speech),
        })
        {
            Check.Equal($"Folgefarbe: {color} wie bisher", ChatPalette.Resolve(new Dictionary<ChatColor, Vector4>(), color), ChatPalette.Default(before));
        }

        // Eine früher gewählte Farbe gilt weiter für alles, was sie bisher gefärbt hat.
        var chosen = new Dictionary<ChatColor, Vector4> { [ChatColor.System] = red, [ChatColor.Linkshell] = red };
        foreach (var kind in ChatChannels.GameMessages.Append(ChatChannelKind.Echo))
            Check.Equal($"Folgefarbe: {kind} behält die alte Wahl", ChatPalette.Resolve(chosen, ChatPalette.ForChannel(kind)), red);

        Check.Equal("Folgefarbe: Kontaktkreis behält die alte Wahl", ChatPalette.Resolve(chosen, ChatColor.Ls5), red);
        Check.Equal("Folgefarbe: weltübergreifend auch", ChatPalette.Resolve(chosen, ChatColor.Cwls5), red);

        // Eine eigene Wahl geht vor, und zwar nur für sich.
        chosen[ChatColor.CrossWorldLinkshell] = blue;
        chosen[ChatColor.Error] = blue;
        Check.Equal("Folgefarbe: die nähere Wahl zählt", ChatPalette.Resolve(chosen, ChatColor.Cwls5), blue);
        Check.Equal("Folgefarbe: Kontaktkreise bleiben", ChatPalette.Resolve(chosen, ChatColor.Ls5), red);
        Check.Equal("Folgefarbe: eigene Wahl", ChatPalette.Resolve(chosen, ChatColor.Error), blue);
        Check.Equal("Folgefarbe: Beute bleibt", ChatPalette.Resolve(chosen, ChatColor.Loot), red);

        // Ohne jede Wahl sind die wichtigsten Meldungen zu unterscheiden.
        ChatColor[] own = [ChatColor.System, ChatColor.Error, ChatColor.CompanyNotice, ChatColor.Loot, ChatColor.Experience, ChatColor.Crafting, ChatColor.Npc, ChatColor.Dice];
        Check.Equal("Meldungsfarbe: unterscheidbar", own.Select(ChatPalette.Default).Distinct().Count(), own.Length);
    }

    private static void FixedSize()
    {
        var size = SettingsWindow.FixedSize;
        Check.Equal("Fenstergröße: fest", BannerWindow.SizeFor(size, new Vector2(1920, 1080), 1f), size);
        Check.Equal("Fenstergröße: auch auf großem Bild", BannerWindow.SizeFor(size, new Vector2(3840, 2160), 1f), size);
        Check.Equal("Fenstergröße: wächst mit der Skalierung", BannerWindow.SizeFor(size, new Vector2(3840, 2160), 2f), size);
        Check.Equal("Fenstergröße: passt auf kleinen Bildschirm", BannerWindow.SizeFor(size, new Vector2(1280, 720), 1.5f), new Vector2(1280 / 1.5f, 480));
    }
}
