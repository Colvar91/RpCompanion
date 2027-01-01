using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace RpCompanion.Models;

/// <summary>Eine anklickbare Stelle im Nachrichtentext. Die Namen stehen im <see cref="SessionSnapshot"/>.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Kind")]
[JsonDerivedType(typeof(ItemLink), "Item")]
[JsonDerivedType(typeof(PlayerLink), "Player")]
[JsonDerivedType(typeof(MapLink), "Map")]
[JsonDerivedType(typeof(PartyLink), "Party")]
[JsonDerivedType(typeof(UrlLink), "Url")]
public abstract record ChatLink(int Start, int Length)
{
    public int End => Start + Length;
}

public sealed record ItemLink(int Start, int Length, uint ItemId, bool IsHq) : ChatLink(Start, Length);

public sealed record PlayerLink(int Start, int Length, string Name, string? World, uint WorldId)
    : ChatLink(Start, Length);

public sealed record MapLink(int Start, int Length, uint TerritoryId, uint MapId, int RawX, int RawY)
    : ChatLink(Start, Length);

/// <summary>Ein Gesuch in der Gruppensuche.</summary>
public sealed record PartyLink(int Start, int Length, uint ListingId) : ChatLink(Start, Length);

public sealed record UrlLink(int Start, int Length, string Url) : ChatLink(Start, Length);

/// <summary>Findet Links in einer Nachricht und überträgt sie auf die Anzeige.</summary>
public static partial class ChatLinks
{
    /// <summary>
    /// Die Links des Spiels mit Positionen im reinen Text (wie <see cref="SeString.TextValue"/>).
    /// Ein Link reicht von seiner Kennung bis zur Endmarke.
    /// </summary>
    public static IReadOnlyList<ChatLink> Read(IEnumerable<Payload> payloads)
    {
        List<ChatLink>? links = null;
        Payload? open = null;
        var start = 0;
        var position = 0;

        foreach (var payload in payloads)
        {
            if (payload is ItemPayload or PlayerPayload or MapLinkPayload or PartyFinderPayload)
            {
                open = payload;
                start = position;
            }
            else if (open is not null && payload is RawPayload raw && raw.Equals(RawPayload.LinkTerminator))
            {
                if (position > start && Create(open, start, position - start) is { } link)
                    (links ??= []).Add(link);

                open = null;
            }
            else if (payload is ITextProvider { Text: { } text })
            {
                position += text.Length;
            }
        }

        return links ?? (IReadOnlyList<ChatLink>)[];
    }

    private static ChatLink? Create(Payload payload, int start, int length) => payload switch
    {
        ItemPayload item => new ItemLink(start, length, item.ItemId, item.IsHQ),
        PlayerPayload player => new PlayerLink(
            start, length, player.PlayerName, player.World.ValueNullable?.Name.ExtractText(), player.World.RowId),
        MapLinkPayload map => new MapLink(
            start, length, map.TerritoryType.RowId, map.Map.RowId, map.RawX, map.RawY),
        PartyFinderPayload party when party.LinkType != PartyFinderPayload.PartyFinderLinkType.PartyFinderNotification
            => new PartyLink(start, length, party.ListingId),
        _ => null,
    };

    /// <summary>Alle Links einer Nachricht samt Webadressen, nach Position geordnet.</summary>
    public static IReadOnlyList<ChatLink> WithUrls(IReadOnlyList<ChatLink> links, string text)
    {
        var all = new List<ChatLink>(links);

        foreach (Match match in Url().Matches(text))
        {
            var address = TrimEnd(match.Value);
            var end = match.Index + address.Length;
            if (links.Any(link => match.Index < link.End && end > link.Start))
                continue;

            // Mit dem Doppelpunkt, denn auch "httpbin.org" beginnt mit "http".
            var hasProtocol = address.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || address.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            all.Add(new UrlLink(match.Index, address.Length, hasProtocol ? address : $"https://{address}"));
        }

        all.Sort((a, b) => a.Start.CompareTo(b.Start));
        return all;
    }

    /// <summary>
    /// Satzzeichen am Ende gehören zum Satz, Sternchen zur Handlung. Eine Klammer zählt nur dann
    /// zur Adresse, wenn sie dort auch geöffnet wurde (".../wiki/Aria_(Lied)").
    /// </summary>
    private static string TrimEnd(string address)
    {
        const string marks = ".,;:!?…*\"'“”„‘’»«";
        var end = address.Length;
        while (end > 0 && address[end - 1] switch
               {
                   ')' => IsUnopened('(', ')'),
                   ']' => IsUnopened('[', ']'),
                   var last => marks.Contains(last),
               })
        {
            end--;
        }

        return address[..end];

        bool IsUnopened(char open, char close) =>
            address.AsSpan(0, end).Count(close) > address.AsSpan(0, end).Count(open);
    }

    /// <summary>
    /// Die Links bezogen auf die angezeigte Zeile, samt dem Namen davor, wenn er zu
    /// einem Spieler gehört.
    /// </summary>
    /// <param name="speaker">Der Name vorn in der Zeile, wenn es nicht der volle ist, siehe <see cref="ChatLine.Dialog"/>.</param>
    public static IReadOnlyList<ChatLink> ForLine(ChatEntry entry, string line, string? speaker = null)
    {
        if (!line.EndsWith(entry.Text, StringComparison.Ordinal))
            return [];

        var offset = line.Length - entry.Text.Length;
        var links = Shift(entry.Links, offset);
        if (SenderOf(entry) is not { } sender)
            return links;

        // Beim eigenen Geflüsterten nennt das Spiel den Empfänger, vorn steht aber man selbst.
        if (speaker is not null)
        {
            return entry.Type == XivChatType.TellOutgoing
                ? links
                : [sender with { Start = 0, Length = speaker.Length }, .. links];
        }

        var at = line.IndexOf(entry.SenderName, StringComparison.Ordinal);
        var length = entry.SenderName.Length;
        if (at < 0 || at + length > offset)
            return links;

        // Die Welt in Klammern gehört mit zum Namen.
        var world = $" ({entry.SenderWorld})";
        if (line.AsSpan(at + length).StartsWith(world))
            length += world.Length;

        return [sender with { Start = at, Length = length }, .. links];
    }

    /// <summary>
    /// Die Person, die geschrieben hat; null bei Systemmeldungen. Ohne Stelle im Text.
    /// Beim eigenen Namen liefert das Spiel keine Welt, die Nummer ist dann 0.
    /// </summary>
    public static PlayerLink? SenderOf(ChatEntry entry) =>
        entry.SenderName.Length == 0
        || entry.Type == XivChatType.Echo || ChatChannels.IsGameMessage(entry.Type)
            ? null
            : new PlayerLink(0, 0, entry.SenderName, entry.SenderWorld, entry.SenderWorldId);

    /// <summary>
    /// Im Text hängt das Spiel Spielern anderer Welten die Welt direkt an den Namen; das
    /// Symbol dazwischen geht im reinen Text verloren ("Aria WindShiva winkt"). Daraus
    /// wird "Aria Wind (Shiva)" oder, ohne Servernamen, "Aria Wind".
    /// </summary>
    public static ChatEntry WithWorldNames(ChatEntry entry, bool show)
    {
        var text = entry.Text;
        List<ChatLink>? links = null;

        // Von hinten, damit die Positionen davor gültig bleiben.
        for (var i = entry.Links.Count - 1; i >= 0; i--)
        {
            if (entry.Links[i] is not PlayerLink { World: { Length: > 0 } world } player
                || !text.AsSpan(Math.Min(player.End, text.Length)).StartsWith(world))
            {
                continue;
            }

            var suffix = show ? $" ({world})" : string.Empty;
            text = string.Concat(text.AsSpan(0, player.End), suffix, text.AsSpan(player.End + world.Length));

            links ??= [.. entry.Links];
            links[i] = player with { Length = player.Length + suffix.Length };
            for (var after = i + 1; after < links.Count; after++)
                links[after] = links[after] with { Start = links[after].Start + suffix.Length - world.Length };
        }

        return links is null ? entry : entry with { Text = text, Links = links };
    }

    /// <summary>Verschiebt alle Links, etwa wenn vor dem Text etwas wegfällt oder hinzukommt.</summary>
    public static IReadOnlyList<ChatLink> Shift(IReadOnlyList<ChatLink> links, int offset) =>
        offset == 0 || links.Count == 0
            ? links
            : [.. links.Select(link => link with { Start = Math.Max(0, link.Start + offset) })];

    /// <summary>
    /// Teilt die farbigen Textstücke an den Linkgrenzen. Stücke innerhalb eines
    /// Links erhalten dessen Nummer (ab 1). Die Links müssen geordnet sein.
    /// </summary>
    public static IReadOnlyList<TextSegment> Mark(IReadOnlyList<TextSegment> segments, IReadOnlyList<ChatLink> links)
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

    // Japanische Schrift und Satzzeichen dazu. Ohne Leerzeichen geschrieben, grenzen sie direkt
    // an eine Adresse.
    private const string Japanese = @"\u3005-\u3007\u3040-\u30FF\u3400-\u9FFF\uF900-\uFAFF\uFF66-\uFF9F";
    private const string JapaneseMarks = @"\u3000-\u3004\u3008-\u303F\uFF00-\uFF65";

    // Japanisch gehört nur dazu, wenn ein Abschnitt der Adresse damit beginnt (".../wiki/エオルゼア").
    private const string UrlPart = $@"(?:[^\s<>""{Japanese}{JapaneseMarks}]|(?<=[/=#_(\-{Japanese}])[{Japanese}])";

    // Mit Protokoll alles, sonst nur Namen mit gängiger Endung (z. B. name.carrd.co).
    [GeneratedRegex(
        $@"(?<![\w@./-[{Japanese}]])(https?://{UrlPart}+|([a-z0-9-]+\.)+(com|net|org|co|gg|io|me|de|fr|jp|uk|info|xyz|tv|app)(?![a-z0-9-])(/{UrlPart}*)?)",
        RegexOptions.IgnoreCase)]
    private static partial Regex Url();
}
