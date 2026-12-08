using System.Numerics;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Fenster im sichtbaren Bereich halten.</summary>
public static class ScreenBoundsTests
{
    // Links ein Full-HD-Monitor, rechts daneben ein höherer.
    private static readonly ScreenArea[] TwoMonitors =
    [
        new(new Vector2(0, 0), new Vector2(1920, 1080)),
        new(new Vector2(1920, 0), new Vector2(2560, 1440)),
    ];

    private static readonly Vector2 Size = new(500, 300);

    public static void Run()
    {
        static void Case(string name, float x, float y, float expectedX, float expectedY) =>
            Check.Equal($"Bildschirm: {name}", ScreenBounds.Clamp(new Vector2(x, y), Size, TwoMonitors), new Vector2(expectedX, expectedY));

        Case("innen bleibt", 100, 100, 100, 100);
        Case("links hinaus", -200, 100, 0, 100);
        Case("oben hinaus", 100, -50, 100, 0);
        Case("rechts hinaus", 4300, 100, 3980, 100);
        Case("zwischen zwei Monitoren erlaubt", 1700, 200, 1700, 200);
        Case("unten links hinaus", 100, 1000, 100, 780);
        Case("rechter Monitor ist höher", 2500, 1100, 2500, 1100);
        Case("Übergang unten, meist links", 1500, 900, 1420, 780);
        Case("Übergang unten, meist rechts", 1800, 900, 1920, 900);
        Case("ganz außerhalb", 9000, 9000, 3980, 1140);

        var small = new[] { new ScreenArea(Vector2.Zero, new Vector2(400, 200)) };
        Check.Equal("Bildschirm: Fenster zu groß", ScreenBounds.Clamp(new Vector2(50, 50), Size, small), Vector2.Zero);

        var mirrored = new[] { TwoMonitors[0], TwoMonitors[0] };
        Check.Equal("Bildschirm: gespiegelt", ScreenBounds.Clamp(new Vector2(1670, 100), Size, mirrored), new Vector2(1420, 100));

        // Egal wohin gezogen: Das Ergebnis ist immer vollständig sichtbar und stabil.
        var random = new Random(4);
        for (var i = 0; i < 2000; i++)
        {
            var start = new Vector2(random.Next(-3000, 7000), random.Next(-2000, 4000));
            var once = ScreenBounds.Clamp(start, Size, TwoMonitors);
            Check.Equal("Bildschirm: stabil", ScreenBounds.Clamp(once, Size, TwoMonitors), once);
        }
    }
}
