using System.Numerics;

namespace RpCompanion.Models;

/// <summary>Größer ziehen an der Ecke oben rechts: Die linke untere Ecke bleibt stehen.</summary>
public static class CornerResize
{
    /// <param name="bottomLeft">Die Ecke, die stehen bleibt.</param>
    /// <param name="topRight">Wohin die Ecke oben rechts gezogen wird.</param>
    /// <param name="minimum">Kleinste Größe des Fensters.</param>
    /// <returns>Neue linke obere Ecke und Größe.</returns>
    public static (Vector2 Position, Vector2 Size) Apply(Vector2 bottomLeft, Vector2 topRight, Vector2 minimum)
    {
        var size = new Vector2(
            Math.Max(minimum.X, topRight.X - bottomLeft.X),
            Math.Max(minimum.Y, bottomLeft.Y - topRight.Y));
        return (new Vector2(bottomLeft.X, bottomLeft.Y - size.Y), size);
    }
}
