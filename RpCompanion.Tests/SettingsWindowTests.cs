using System.Globalization;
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
        Check.Equal("Kanalfarbe: Kontaktkreis", ChatPalette.ForChannel(ChatChannelKind.Cwls1), ChatColor.Linkshell);
        Check.Equal("Kanalfarbe: Echo", ChatPalette.ForChannel(ChatChannelKind.Echo), ChatColor.System);
    }
}
