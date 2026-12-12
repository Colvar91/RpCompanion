using System.Numerics;

namespace RpCompanion.Models;

/// <summary>Ein Rechteck auf dem Bildschirm in Pixeln, links oben ist (0, 0).</summary>
public readonly record struct Area(float Left, float Top, float Right, float Bottom)
{
    public float Width => Right - Left;

    public float Height => Bottom - Top;

    /// <summary>Teilen sich mehr als eine Kante; bloßes Berühren zählt nicht.</summary>
    public bool Overlaps(Area other) =>
        Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;

    public Area MoveTo(float left, float top) => new(left, top, left + Width, top + Height);

    public bool Contains(Vector2 point) => point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
}

/// <summary>
/// Sucht für einen Tooltip des Spiels einen Platz, an dem er unsere Fenster nicht
/// verdeckt: erst neben dem Mauszeiger, dann neben dem Fenster selbst. Bleibt er im Bild.
/// </summary>
public static class TooltipPlacement
{
    /// <summary>Abstand zum Mauszeiger und zu den Fenstern.</summary>
    public const float Gap = 12;

    /// <returns>Die neue Fläche, oder null, wenn er bleiben kann, wo er ist (oder nirgends passt).</returns>
    public static Area? Place(Area tooltip, IReadOnlyList<Area> windows, Vector2 cursor, Area screen)
    {
        if (!windows.Any(window => window.Overlaps(tooltip)))
            return null;

        var width = tooltip.Width;
        var height = tooltip.Height;

        // Am liebsten in der Nähe des Mauszeigers, wo man ihn erwartet.
        var candidates = new List<Vector2>
        {
            new(cursor.X + Gap, tooltip.Top),
            new(cursor.X - Gap - width, tooltip.Top),
            new(tooltip.Left, cursor.Y + Gap),
            new(tooltip.Left, cursor.Y - Gap - height),
        };

        // Sonst direkt neben einem der Fenster.
        foreach (var window in windows)
        {
            candidates.Add(new Vector2(window.Right + Gap, tooltip.Top));
            candidates.Add(new Vector2(window.Left - Gap - width, tooltip.Top));
            candidates.Add(new Vector2(tooltip.Left, window.Top - Gap - height));
            candidates.Add(new Vector2(tooltip.Left, window.Bottom + Gap));
        }

        foreach (var candidate in candidates)
        {
            var placed = tooltip.MoveTo(
                Math.Clamp(candidate.X, screen.Left, Math.Max(screen.Left, screen.Right - width)),
                Math.Clamp(candidate.Y, screen.Top, Math.Max(screen.Top, screen.Bottom - height)));

            // Am Bildschirmrand schiebt das Klemmen ihn womöglich unter den Mauszeiger zurück.
            if (!placed.Contains(cursor) && !windows.Any(window => window.Overlaps(placed)))
                return placed;
        }

        return null;
    }
}
