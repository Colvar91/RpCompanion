using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <param name="Hovered">Die Maus steht auf der Nachricht.</param>
/// <param name="Link">Der Link unter dem Mauszeiger.</param>
public readonly record struct LineHit(bool Hovered, ChatLink? Link);

/// <summary>Zeichnet eine Zeile des Chatverlaufs mit Farben und RP-Hervorhebung.</summary>
public static class ChatMessageRenderer
{
    /// <summary>Diese RP-Zeichen im Verlauf weglassen; dieselbe Sammlung wie in den Einstellungen.</summary>
    public static IReadOnlySet<RpMark> HiddenMarkers { get; set; } = new HashSet<RpMark>();

    /// <param name="speaker">
    /// Im Messenger der kurze Name vor der Nachricht; Eigenes bekommt dort einen helleren Ton.
    /// </param>
    /// <param name="selection">Macht den Text mit der Maus markierbar.</param>
    /// <returns>Ob die Maus auf der Zeile steht und dabei auf welchem Link.</returns>
    public static LineHit Draw(
        ChatEntry entry,
        bool showTimestamp,
        bool showWorld,
        Func<ChatLink, Vector4?> linkColor,
        NameMask? mask = null,
        bool rpColors = true,
        string? speaker = null,
        HistorySelection? selection = null)
    {
        if (entry.IsDivider)
            return new LineHit(DrawDivider(entry, showTimestamp, selection), null);

        var original = entry;
        entry = Shown(entry, showWorld, mask);

        var baseColor = ChatColors.Of(entry.Type);
        if (speaker is not null && entry.Type == XivChatType.TellOutgoing)
            baseColor = Vector4.Lerp(baseColor, Vector4.One, 0.65f);

        // Der Zeitstempel steht für sich: Umbrochene Zeilen rücken bündig unter den Text.
        if (showTimestamp)
            DrawTimestamp(entry, baseColor);

        // Immer selbst umbrochen: Nur so ist bekannt, wo jedes Zeichen steht.
        var (segments, links, highlightColor) = Compose(entry, showWorld, rpColors, speaker);
        var hovered = DrawColored(
            segments,
            baseColor,
            highlightColor,
            number => linkColor(links[number - 1]),
            (origin, runs) => selection?.Place(original.Id, origin, runs));

        var link = hovered > 0 ? links[hovered - 1] : null;

        // Der Absender steht vorn; unter einem Decknamen zählt für Aktionen die echte Person.
        if (hovered == 1 && links.Count > entry.Links.Count && ChatLinks.SenderOf(original) is { } sender)
            link = sender;

        return new LineHit(IsLineHovered(), link);
    }

    /// <summary>Der Text einer Nachricht samt Namen davor, genau wie er angezeigt wird, ohne die Uhrzeit.</summary>
    public static string TextOf(ChatEntry entry, bool showWorld, NameMask mask, bool rpColors, string? speaker) =>
        entry.IsDivider
            ? entry.Text
            : string.Concat(Compose(Shown(entry, showWorld, mask), showWorld, rpColors, speaker)
                .Segments.Select(segment => segment.Text));

    private static ChatEntry Shown(ChatEntry entry, bool showWorld, NameMask? mask) =>
        mask?.Apply(entry, showWorld) ?? ChatLinks.WithWorldNames(entry, showWorld);

    /// <summary>Zerlegt die Zeile in ihre farbigen Stücke und Links; ausgeblendete RP-Zeichen fehlen schon.</summary>
    private static (IReadOnlyList<TextSegment> Segments, IReadOnlyList<ChatLink> Links, Vector4 Highlight) Compose(
        ChatEntry entry, bool showWorld, bool rpColors, string? speaker)
    {
        var line = speaker is null ? ChatLine.Format(entry, showWorld) : ChatLine.Dialog(entry, speaker);
        var links = ChatLinks.ForLine(entry, line, speaker);
        var (segments, highlightColor) = rpColors ? Highlights(entry) : ([], default);

        // Der Name davor bleibt in der Grundfarbe.
        var all = new List<TextSegment>();
        if (line.EndsWith(entry.Text, StringComparison.Ordinal))
        {
            all.Add(new TextSegment(line[..^entry.Text.Length], IsHighlighted: false));
            all.AddRange(segments.Count > 0 ? segments : [new TextSegment(entry.Text, IsHighlighted: false)]);
        }
        else
        {
            all.Add(new TextSegment(line, IsHighlighted: false));
        }

        return (HighlightSegmenter.WithoutMarkers(ChatLinks.Mark(all, links), HiddenMarkers), links, highlightColor);
    }

    private static bool IsLineHovered() => ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

    /// <summary>
    /// Die Uhrzeit vor der Nachricht, danach geht es in derselben Zeile weiter. Im Spiel-Look
    /// wie dort in eckigen Klammern und in der Farbe der Nachricht.
    /// </summary>
    private static void DrawTimestamp(ChatEntry entry, Vector4 lineColor)
    {
        var time = entry.Time.ToString("HH:mm");
        if (Theme.GameLook)
            Theme.Text($"[{time}]", lineColor);
        else
            ImGui.TextColored(Theme.Muted, time);

        ImGui.SameLine();
    }

    /// <summary>Trennlinie: der Text mittig, links und rechts davon eine feine Linie.</summary>
    private static bool DrawDivider(ChatEntry entry, bool showTimestamp, HistorySelection? selection)
    {
        if (showTimestamp)
            DrawTimestamp(entry, Theme.Muted);

        var scale = ImGuiHelpers.GlobalScale;
        var available = ImGui.GetContentRegionAvail().X;
        var size = ImGui.CalcTextSize(entry.Text);

        // Zu schmal für Linien: nur der Text, notfalls umbrochen.
        if (size.X + 40 * scale > available)
        {
            DrawColored(
                [new TextSegment(entry.Text, IsHighlighted: false)], Theme.Gold, Theme.Gold,
                placed: (origin, runs) => selection?.Place(entry.Id, origin, runs));
            return IsLineHovered();
        }

        var start = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(available, size.Y));

        var draw = ImGui.GetWindowDrawList();
        var textX = start.X + MathF.Floor((available - size.X) / 2);
        var y = MathF.Floor(start.Y + size.Y / 2) + 0.5f;
        var gap = 8 * scale;
        var line = ImGui.GetColorU32(Theme.Gold with { W = 0.4f });
        draw.AddLine(new Vector2(start.X, y), new Vector2(textX - gap, y), line, scale);
        draw.AddLine(new Vector2(textX + size.X + gap, y), new Vector2(start.X + available, y), line, scale);
        selection?.Place(entry.Id, start, [new TextRun(entry.Text, IsHighlighted: false, textX - start.X, Line: 0)]);
        Theme.AddText(draw, new Vector2(textX, start.Y), ImGui.GetColorU32(Theme.Gold), entry.Text);
        return IsLineHovered();
    }

    /// <summary>
    /// In Emotes wird die Rede weiß, in gesprochenem Text werden Handlungen orange.
    /// Spiel-Emotes und Systemmeldungen bleiben einfarbig.
    /// </summary>
    private static (IReadOnlyList<TextSegment> Segments, Vector4 Color) Highlights(ChatEntry entry)
    {
        if (entry.Type == XivChatType.CustomEmote)
            return (HighlightSegmenter.Speech(entry.Text), ChatColors.Speech);

        // Echo ist dabei, damit man die Farben ungestört ausprobieren kann.
        var isPlayerText = entry.Type == XivChatType.Echo
            || (entry.Type != XivChatType.StandardEmote
                && ChatCategories.Of(entry.Type) != ChatCategory.System);

        return isPlayerText
            ? (HighlightSegmenter.Actions(entry.Text, ChatColors.QuotesEverywhere), ChatColors.Emote)
            : ([], default);
    }

    /// <summary>Umbrochener Text in zwei Farben; Links bekommen ihre eigene.</summary>
    /// <param name="placed">Erfährt vor dem Zeichnen, wo jedes Stück steht, und kann etwas darunterlegen.</param>
    /// <returns>Nummer des Links unter dem Mauszeiger, sonst 0.</returns>
    public static int DrawColored(
        IReadOnlyList<TextSegment> segments,
        Vector4 baseColor,
        Vector4 highlightColor,
        Func<int, Vector4?>? linkColor = null,
        Action<Vector2, IReadOnlyList<TextRun>>? placed = null)
    {
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();
        var runs = TextLayout.Wrap(segments, width, text => ImGui.CalcTextSize(text).X);

        placed?.Invoke(origin, runs);

        var drawList = ImGui.GetWindowDrawList();
        var normal = ImGui.GetColorU32(baseColor);
        var highlighted = ImGui.GetColorU32(highlightColor);
        var lines = 1;
        var hoveredLink = 0;
        var windowHovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

        foreach (var run in runs)
        {
            var position = origin + new Vector2(run.X, run.Line * lineHeight);
            var color = !run.IsHighlighted ? normal
                : run.Mark == RpMark.None ? highlighted
                : ImGui.GetColorU32(ChatColors.OfMark(run.Mark, highlightColor));
            lines = Math.Max(lines, run.Line + 1);

            if (run.Link > 0 && linkColor is not null)
            {
                // Ohne eigene Farbe (Namen) bleibt die der Zeile.
                if (linkColor(run.Link) is { } own)
                    color = ImGui.GetColorU32(own);

                var end = position + new Vector2(ImGui.CalcTextSize(run.Text).X, lineHeight);
                if (windowHovered && ImGui.IsMouseHoveringRect(position, end))
                {
                    hoveredLink = run.Link;
                    drawList.AddLine(new Vector2(position.X, end.Y - 1), new Vector2(end.X, end.Y - 1), color);
                }
            }

            Theme.AddText(drawList, position, color, run.Text);
        }

        // Platz im Layout belegen, damit Abstände und Scrollen stimmen.
        ImGui.Dummy(new Vector2(width, lines * lineHeight));
        return hoveredLink;
    }
}
