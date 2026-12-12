using System.Numerics;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Tooltips des Spiels rücken neben den Chat, statt ihn zu verdecken.</summary>
public static class TooltipPlacementTests
{
    private static readonly Area Screen = new(0, 0, 1920, 1080);

    public static void Run()
    {
        var chat = new Area(0, 720, 520, 1080);
        var tooltip = new Area(300, 600, 676, 900);

        Check.True("Tooltip: frei bleibt er, wo er ist", TooltipPlacement.Place(new Area(900, 100, 1276, 400), [chat], new Vector2(880, 90), Screen) is null);

        var placed = TooltipPlacement.Place(tooltip, [chat], new Vector2(290, 760), Screen);
        Check.True("Tooltip: wird verschoben", placed is not null);
        Check.True("Tooltip: verdeckt den Chat nicht mehr", !placed!.Value.Overlaps(chat));
        Check.True("Tooltip: bleibt im Bild", placed.Value.Left >= 0 && placed.Value.Right <= 1920 && placed.Value.Top >= 0 && placed.Value.Bottom <= 1080);
        Check.Equal("Tooltip: Größe bleibt", (placed.Value.Width, placed.Value.Height), (376f, 300f));
        // Neben dem Mauszeiger läge er hier noch auf dem Chat, also direkt rechts daneben.
        Check.Equal("Tooltip: rechts neben dem Chat", placed.Value.Left, 520 + TooltipPlacement.Gap);

        // Ist neben dem Mauszeiger Platz, bleibt er dort.
        var near = TooltipPlacement.Place(new Area(100, 400, 476, 760), [chat], new Vector2(560, 500), Screen);
        Check.Equal("Tooltip: zuerst neben dem Mauszeiger", near?.Left, 560 + TooltipPlacement.Gap);

        // Chat rechts unten: dann eben links vom Mauszeiger.
        var right = new Area(1400, 700, 1920, 1080);
        var left = TooltipPlacement.Place(new Area(1500, 600, 1876, 900), [right], new Vector2(1490, 760), Screen);
        Check.True("Tooltip: links, wenn rechts kein Platz ist", left is { } l && l.Right <= 1490 && !l.Overlaps(right));

        // Chat und Schreibfenster: an keinem von beiden.
        var editor = new Area(600, 300, 1200, 700);
        var both = TooltipPlacement.Place(new Area(500, 500, 876, 800), [chat, editor], new Vector2(510, 650), Screen);
        Check.True("Tooltip: verdeckt keines der Fenster", both is { } b && !b.Overlaps(chat) && !b.Overlaps(editor));

        // Maus zwischen Chat und rechtem Rand: "rechts neben der Maus" schöbe ihn am Rand
        // zurück unter die Maus, ebenso "rechts neben dem Chat". Dann links vom Chat.
        var middleChat = new Area(1000, 0, 1500, 1080);
        var mouse = new Vector2(1750, 500);
        var edge = TooltipPlacement.Place(new Area(1300, 400, 1676, 700), [middleChat], mouse, Screen);
        Check.True("Tooltip: nie unter dem Mauszeiger", edge is { } e && !e.Contains(mouse) && !e.Overlaps(middleChat));
        Check.Equal("Tooltip: dann links vom Chat", edge?.Right, 1000 - TooltipPlacement.Gap);

        // Ist der Bildschirm voll, bleibt er lieber, wo er ist.
        var full = new Area(0, 0, 1920, 1080);
        Check.True("Tooltip: kein Platz, keine Bewegung", TooltipPlacement.Place(tooltip, [full], new Vector2(10, 10), Screen) is null);
    }
}
