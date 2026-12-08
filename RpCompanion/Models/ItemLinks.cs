using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace RpCompanion.Models;

/// <summary>Ein verlinkter Gegenstand und wo sein Name im Nachrichtentext steht.</summary>
public sealed record ItemLink(int Start, int Length, uint ItemId, bool IsHq)
{
    public int End => Start + Length;
}

/// <summary>Findet Gegenstandslinks in einer Nachricht und überträgt sie auf die Anzeige.</summary>
public static class ItemLinks
{
    /// <summary>
    /// Die Links mit Positionen im reinen Text (wie <see cref="SeString.TextValue"/>).
    /// Ein Link reicht vom Gegenstand bis zur Endmarke.
    /// </summary>
    public static IReadOnlyList<ItemLink> Read(IEnumerable<Payload> payloads)
    {
        List<ItemLink>? links = null;
        ItemPayload? open = null;
        var start = 0;
        var position = 0;

        foreach (var payload in payloads)
        {
            if (payload is ItemPayload item)
            {
                open = item;
                start = position;
            }
            else if (open is not null && payload is RawPayload raw && raw.Equals(RawPayload.LinkTerminator))
            {
                if (position > start)
                    (links ??= []).Add(new ItemLink(start, position - start, open.ItemId, open.IsHQ));

                open = null;
            }
            else if (payload is ITextProvider { Text: { } text })
            {
                position += text.Length;
            }
        }

        return links ?? (IReadOnlyList<ItemLink>)[];
    }

    /// <summary>Verschiebt alle Links, etwa wenn vor dem Text etwas wegfällt oder hinzukommt.</summary>
    public static IReadOnlyList<ItemLink> Shift(IReadOnlyList<ItemLink> links, int offset) =>
        offset == 0 || links.Count == 0
            ? links
            : [.. links.Select(link => link with { Start = Math.Max(0, link.Start + offset) })];

    /// <summary>
    /// Teilt die farbigen Textstücke an den Linkgrenzen. Stücke innerhalb eines
    /// Links erhalten dessen Nummer (ab 1).
    /// </summary>
    public static IReadOnlyList<TextSegment> Mark(IReadOnlyList<TextSegment> segments, IReadOnlyList<ItemLink> links)
    {
        if (links.Count == 0)
            return segments;

        var marked = new List<TextSegment>();
        var segmentStart = 0;

        foreach (var segment in segments)
        {
            var segmentEnd = segmentStart + segment.Text.Length;
            var position = segmentStart;

            for (var i = 0; i < links.Count; i++)
            {
                var from = Math.Max(position, links[i].Start);
                var to = Math.Min(segmentEnd, links[i].End);
                if (from >= to)
                    continue;

                Add(position, from, 0);
                Add(from, to, i + 1);
                position = to;
            }

            Add(position, segmentEnd, 0);
            segmentStart = segmentEnd;

            void Add(int from, int to, int link)
            {
                if (to > from)
                    marked.Add(segment with { Text = segment.Text[(from - segmentStart)..(to - segmentStart)], Link = link });
            }
        }

        return marked;
    }
}
