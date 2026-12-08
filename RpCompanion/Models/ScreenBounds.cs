using System.Numerics;

namespace RpCompanion.Models;

/// <summary>Die Fläche eines Bildschirms (oder des Spielfensters).</summary>
public readonly record struct ScreenArea(Vector2 Position, Vector2 Size);

/// <summary>
/// Hält ein Fenster im sichtbaren Bereich. Über zwei aneinandergrenzende Bildschirme
/// darf es ragen, damit man es ungehindert hinüberziehen kann.
/// </summary>
public static class ScreenBounds
{
    /// <returns>Die Position, an der das Fenster vollständig sichtbar ist.</returns>
    public static Vector2 Clamp(Vector2 position, Vector2 size, IReadOnlyList<ScreenArea> screens)
    {
        if (screens.Count == 0)
            return position;

        // Gespiegelte Bildschirme melden dieselbe Fläche doppelt.
        var areas = screens.Distinct().ToList();

        // Bildschirme überlappen sich nicht: Die Summe ist der sichtbare Teil.
        var visible = areas.Sum(area => Overlap(position, size, area));

        // Ein Streifen von einem Pixel wird verziehen (Rundungen).
        if (visible >= size.X * size.Y - (size.X + size.Y))
            return position;

        // Auf den Bildschirm schieben, auf dem das Fenster am meisten liegt,
        // sonst auf den nächstgelegenen.
        var center = position + size / 2;
        var target = areas
            .OrderByDescending(area => Overlap(position, size, area))
            .ThenBy(area => Vector2.DistanceSquared(center, area.Position + area.Size / 2))
            .First();

        return new Vector2(
            ClampAxis(position.X, size.X, target.Position.X, target.Size.X),
            ClampAxis(position.Y, size.Y, target.Position.Y, target.Size.Y));
    }

    private static float Overlap(Vector2 position, Vector2 size, ScreenArea area)
    {
        var overlap = Vector2.Min(position + size, area.Position + area.Size) - Vector2.Max(position, area.Position);
        return Math.Max(0, overlap.X) * Math.Max(0, overlap.Y);
    }

    // Ist das Fenster größer als der Bildschirm, bleibt wenigstens die linke obere Ecke sichtbar.
    private static float ClampAxis(float value, float length, float start, float space) =>
        length >= space ? start : Math.Clamp(value, start, start + space - length);
}
