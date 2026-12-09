using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Wie viel von einem Fenster übrig bleibt, wenn andere davorliegen.</summary>
public static class FreeSpaceTests
{
    public static void Run()
    {
        Nothing();
        OneInTheMiddle();
        Overlapping();
        EveryPointExactlyOnce();
    }

    private static float Total(IEnumerable<Area> areas) => areas.Sum(a => (a.Right - a.Left) * (a.Bottom - a.Top));

    private static void Nothing()
    {
        var window = new Area(0, 0, 100, 50);
        Check.Equal("Frei: nichts davor", FreeSpace.Of(window, []).Single(), window);
        Check.Equal("Frei: daneben", FreeSpace.Of(window, [new Area(200, 0, 300, 50)]).Single(), window);
        Check.Equal("Frei: ganz verdeckt", FreeSpace.Of(window, [new Area(-5, -5, 200, 200)]).Count, 0);
    }

    private static void OneInTheMiddle()
    {
        var free = FreeSpace.Of(new Area(0, 0, 100, 100), [new Area(20, 20, 60, 60)]);
        Check.Equal("Frei: Fläche in der Mitte", Total(free), 8400f);
        Check.True("Frei: Loch bleibt leer", !free.Any(a => a.Contains(30, 30)));
        Check.True("Frei: Rand bleibt", free.Any(a => a.Contains(5, 5)) && free.Any(a => a.Contains(80, 30)));
    }

    private static void Overlapping()
    {
        // Zwei sich schneidende Fenster und eines, das über den Rand ragt.
        var blocked = new[] { new Area(10, 10, 50, 50), new Area(30, 30, 70, 70), new Area(90, -20, 150, 20) };
        var free = FreeSpace.Of(new Area(0, 0, 100, 100), blocked);

        // 10000 minus Vereinigung (1600 + 1600 - 400) minus 10 mal 20 am Rand.
        Check.Equal("Frei: Überschneidungen nur einmal abgezogen", Total(free), 10000f - 2800f - 200f);
    }

    private static void EveryPointExactlyOnce()
    {
        var window = new Area(0, 0, 60, 40);
        Area[] blocked = [new Area(5, 5, 25, 25), new Area(20, 15, 45, 38), new Area(50, 0, 80, 12)];
        var free = FreeSpace.Of(window, blocked);

        var wrong = 0;
        for (var x = 0; x < 60; x++)
        {
            for (var y = 0; y < 40; y++)
            {
                var covered = blocked.Any(b => b.Contains(x + 0.5f, y + 0.5f));
                var inside = free.Count(a => a.Contains(x + 0.5f, y + 0.5f));
                if (inside != (covered ? 0 : 1))
                    wrong++;
            }
        }

        Check.Equal("Frei: jeder Punkt genau einmal oder gar nicht", wrong, 0);
    }
}
