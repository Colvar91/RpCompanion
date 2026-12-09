namespace RpCompanion.Models;

/// <summary>Ein Rechteck auf dem Bildschirm in Pixeln.</summary>
public readonly record struct Area(float Left, float Top, float Right, float Bottom)
{
    public bool IsEmpty => Right <= Left || Bottom <= Top;

    public Area Intersect(Area other) => new(
        Math.Max(Left, other.Left), Math.Max(Top, other.Top),
        Math.Min(Right, other.Right), Math.Min(Bottom, other.Bottom));

    public bool Contains(float x, float y) => x >= Left && x < Right && y >= Top && y < Bottom;

    public bool Overlaps(Area other) => !Intersect(other).IsEmpty;
}

/// <summary>
/// Teilt, was von einer Fläche übrig bleibt, wenn andere Flächen darüberliegen, in
/// Rechtecke ohne Überschneidung. Damit lässt sich ein Fenster so zeichnen, als läge
/// anderes davor.
/// </summary>
public static class FreeSpace
{
    /// <param name="area">Die Fläche, die gezeichnet werden soll.</param>
    /// <param name="blocked">Was darüberliegt; darf überstehen und sich überschneiden.</param>
    public static IReadOnlyList<Area> Of(Area area, IReadOnlyList<Area> blocked)
    {
        var covers = blocked.Select(item => item.Intersect(area)).Where(item => !item.IsEmpty).ToList();
        if (covers.Count == 0)
            return area.IsEmpty ? [] : [area];

        // Senkrechte Streifen zwischen den Kanten; in jedem bleibt eine Folge freier Abschnitte.
        var edges = covers.SelectMany(item => new[] { item.Left, item.Right })
            .Append(area.Left).Append(area.Right).Distinct().Order().ToList();

        var result = new List<Area>();
        for (var i = 0; i + 1 < edges.Count; i++)
        {
            var left = edges[i];
            var right = edges[i + 1];
            var y = area.Top;

            foreach (var cover in covers.Where(item => item.Left <= left && item.Right >= right).OrderBy(item => item.Top))
            {
                if (cover.Top > y)
                    Add(new Area(left, y, right, cover.Top));

                y = Math.Max(y, cover.Bottom);
            }

            if (y < area.Bottom)
                Add(new Area(left, y, right, area.Bottom));
        }

        return result;

        // Nebeneinanderliegende Streifen mit gleicher Höhe werden zu einem.
        void Add(Area part)
        {
            var last = result.FindLastIndex(item => item.Right == part.Left && item.Top == part.Top && item.Bottom == part.Bottom);
            if (last >= 0)
                result[last] = result[last] with { Right = part.Right };
            else
                result.Add(part);
        }
    }
}
