namespace RpCompanion.Models;

/// <summary>Welche Tabs in die Leiste passen, wenn der Platz nicht für alle reicht.</summary>
public static class TabOverflow
{
    /// <param name="widths">Breite je Tab samt Abstand, in der Reihenfolge der Leiste.</param>
    /// <param name="room">Platz für alle zusammen.</param>
    /// <param name="moreWidth">Platz für den Knopf, der die übrigen ausklappt.</param>
    /// <param name="active">Der gewählte Tab, -1 ohne; er bleibt immer sichtbar.</param>
    /// <returns>
    /// Die sichtbaren Tabs, in unveränderter Reihenfolge. Ist selbst der wichtigste zu breit,
    /// steht er allein da und muss gekürzt werden.
    /// </returns>
    public static IReadOnlyList<int> Visible(IReadOnlyList<float> widths, float room, float moreWidth, int active)
    {
        if (widths.Count == 0 || widths.Sum() <= room)
            return [.. Enumerable.Range(0, widths.Count)];

        room -= moreWidth;
        var visible = new List<int>();
        if (active >= 0)
        {
            if (widths[active] > room)
                return [active];

            room -= widths[active];
            visible.Add(active);
        }

        for (var i = 0; i < widths.Count; i++)
        {
            if (i == active)
                continue;

            // Ab dem ersten, der nicht passt, klappen alle aus: Die Reihenfolge bleibt erkennbar.
            if (widths[i] > room)
                break;

            room -= widths[i];
            visible.Add(i);
        }

        visible.Sort();
        return visible.Count > 0 ? visible : [0];
    }
}
