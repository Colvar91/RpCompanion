using System.Numerics;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Wo unsere Fenster gerade auf dem Bildschirm liegen, in Koordinaten des Spiels. Die
/// Fenster melden sich beim Zeichnen; was länger nicht gezeichnet wurde, zählt nicht.
/// </summary>
public sealed class ChatScreenAreas
{
    private const long Fresh = 300;

    private readonly Lock sync = new();
    private readonly Dictionary<string, (Area Area, long Tick)> areas = [];
    private Vector2 cursor;

    public void Report(string window, Area area)
    {
        lock (sync)
            areas[window] = (area, Environment.TickCount64);
    }

    public void ReportCursor(Vector2 position)
    {
        lock (sync)
            cursor = position;
    }

    public (IReadOnlyList<Area> Areas, Vector2 Cursor) Current()
    {
        var now = Environment.TickCount64;
        lock (sync)
            return ([.. areas.Values.Where(entry => now - entry.Tick < Fresh).Select(entry => entry.Area)], cursor);
    }
}
