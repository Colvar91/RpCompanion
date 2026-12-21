using System.Numerics;
using Newtonsoft.Json;
using RpCompanion.Models;
using RpCompanion.Windows;

namespace RpCompanion.Tests;

/// <summary>Das Aussehen wie der Chat des Spiels: Einstellung, Bildlaufleiste und Griff.</summary>
public static class GameLookTests
{
    public static void Run()
    {
        Setting();
        PerCharacter();
        Scrollbar();
        CornerGrip();
    }

    private static void Scrollbar()
    {
        Check.Equal("Bildlaufleiste: nichts zu scrollen", ScrollThumb.Place(100, 100, 0, 0, 20), (0f, 100f));
        Check.Equal("Bildlaufleiste: halb sichtbar", ScrollThumb.Place(100, 100, 0, 100, 20), (0f, 50f));
        Check.Equal("Bildlaufleiste: am Ende unten", ScrollThumb.Place(100, 100, 100, 100, 20), (50f, 50f));
        Check.Equal("Bildlaufleiste: über das Ende hinaus", ScrollThumb.Place(100, 100, 150, 100, 20).Top, 50f);
        Check.Equal("Bildlaufleiste: langer Verlauf, Griff nicht zu kurz", ScrollThumb.Place(100, 100, 0, 10000, 20).Length, 20f);
        Check.Equal("Bildlaufleiste: kurze Leiste", ScrollThumb.Place(10, 100, 0, 1000, 20), (0f, 10f));
        Check.Equal("Bildlaufleiste: keine Leiste", ScrollThumb.Place(0, 100, 50, 100, 20), (0f, 0f));

        Check.Equal("Bildlaufleiste: zur Mitte gezogen", ScrollThumb.ScrollFor(25, 100, 50, 100), 50f);
        Check.Equal("Bildlaufleiste: über oben hinaus", ScrollThumb.ScrollFor(-30, 100, 50, 100), 0f);
        Check.Equal("Bildlaufleiste: über unten hinaus", ScrollThumb.ScrollFor(80, 100, 50, 100), 100f);
        Check.Equal("Bildlaufleiste: Griff so lang wie die Leiste", ScrollThumb.ScrollFor(10, 100, 100, 100), 0f);

        // Wohin der Griff gehört und welcher Stand dazu gehört, passt in beide Richtungen.
        for (var scroll = 0f; scroll <= 400; scroll += 37)
        {
            var (top, length) = ScrollThumb.Place(200, 150, scroll, 400, 30);
            Check.True(
                $"Bildlaufleiste: hin und zurück bei {scroll}",
                Math.Abs(ScrollThumb.ScrollFor(top, 200, length, 400) - scroll) < 0.01f);
        }
    }

    private static void CornerGrip()
    {
        var bottomLeft = new Vector2(10, 500);
        var minimum = new Vector2(320, 200);
        Check.Equal(
            "Griff: größer gezogen, unten links bleibt",
            CornerResize.Apply(bottomLeft, new Vector2(610, 100), minimum),
            (new Vector2(10, 100), new Vector2(600, 400)));
        Check.Equal(
            "Griff: nicht kleiner als erlaubt",
            CornerResize.Apply(bottomLeft, new Vector2(100, 450), minimum),
            (new Vector2(10, 300), minimum));
        Check.Equal(
            "Griff: über die feste Ecke hinaus",
            CornerResize.Apply(bottomLeft, new Vector2(-50, 700), minimum),
            (new Vector2(10, 300), minimum));
    }

    private static void Setting()
    {
        var configuration = new Configuration();
        Check.Equal("Spiel-Look: anfangs aus", configuration.ChatLook(), Look.Standard);

        configuration.CompactLook = true;
        Check.Equal("Spiel-Look: kompakt", configuration.ChatLook(), Look.Compact);

        configuration.GameLook = true;
        Check.Equal("Spiel-Look: hat Vorrang vor kompakt", configuration.ChatLook(), Look.Game);

        configuration.CompactLook = false;
        Check.Equal("Spiel-Look: auch allein", configuration.ChatLook(), Look.Game);

        // Gespeichert wird nur der Schalter, nicht das daraus Abgeleitete.
        var json = JsonConvert.SerializeObject(configuration);
        Check.True("Spiel-Look: Schalter gespeichert", json.Contains("\"GameLook\":true", StringComparison.Ordinal));
        Check.True("Spiel-Look: Abgeleitetes nicht gespeichert", !json.Contains("ChatLook", StringComparison.Ordinal));
        Check.Equal(
            "Spiel-Look: übersteht Speichern",
            JsonConvert.DeserializeObject<Configuration>(json)!.ChatLook(),
            Look.Game);
    }

    private static void PerCharacter()
    {
        var configuration = new Configuration();
        var store = new CharacterSettingsStore(configuration);

        store.LogIn(1);
        configuration.GameLook = true;
        store.LogIn(2);
        configuration.GameLook = false;
        store.LogIn(1);
        Check.Equal("Spiel-Look: je Charakter", configuration.GameLook, true);
        store.LogIn(2);
        Check.Equal("Spiel-Look: der andere behält seinen", configuration.GameLook, false);
    }

}
