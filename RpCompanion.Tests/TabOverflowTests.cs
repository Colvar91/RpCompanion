using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Welche Tabs und Gespräche in die Leiste passen und welche ausgeklappt werden.</summary>
public static class TabOverflowTests
{
    public static void Run()
    {
        static void Case(string name, float[] widths, float room, int active, string expected) =>
            Check.Equal($"Überlauf: {name}", string.Join(",", TabOverflow.Visible(widths, room, 20, active)), expected);

        float[] five = [50, 50, 50, 50, 50];
        Case("alle passen genau", five, 250, -1, "0,1,2,3,4");
        Case("einer zu viel", five, 249, -1, "0,1,2,3");
        Case("Platz für den Knopf zählt mit", five, 205, -1, "0,1,2");
        Case("gewählter bleibt sichtbar", five, 180, 4, "0,1,4");
        Case("gewählter ohnehin dabei", five, 180, 1, "0,1,2");
        Case("gewählter zu breit, steht allein da", [50, 50, 200], 150, 2, "2");
        Case("nichts passt", five, 30, -1, "0");
        Case("gar kein Platz", five, -40, 2, "2");
        Case("ein einziger, zu breiter", [50], 30, 0, "0");
        Case("keine Tabs", [], 100, -1, "");
        Case("keine Tabs und kein Platz", [], -10, -1, "");
        Case("keine Lücke in der Reihenfolge", [50, 90, 10], 120, -1, "0");

        var random = new Random(7);
        for (var n = 0; n < 5000; n++)
        {
            var widths = Enumerable.Range(0, random.Next(0, 12)).Select(_ => (float)random.Next(30, 120)).ToArray();
            var room = random.Next(-50, 700);
            var active = widths.Length == 0 ? -1 : random.Next(-1, widths.Length);
            var visible = TabOverflow.Visible(widths, room, 20, active);

            var needed = visible.Sum(i => widths[i]) + (visible.Count < widths.Length ? 20 : 0);
            Check.True("Überlauf: passt, nur ein einzelner darf zu breit sein", visible.Count <= 1 || needed <= room);
            Check.True("Überlauf: nie leer", visible.Count > 0 || widths.Length == 0);
            Check.True("Überlauf: geordnet und einmalig", visible.SequenceEqual(visible.Distinct().Order()));
            Check.True("Überlauf: gewählter immer sichtbar", active < 0 || visible.Contains(active));
        }
    }
}
