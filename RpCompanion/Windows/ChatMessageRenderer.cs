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

    /// <summary>Zeigt Namen aus den RP-Profilen; null, solange es keine gibt.</summary>
    public static RpNames? RpNames { get; set; }

    /// <param name="speaker">
    /// Im Messenger der kurze Name vor der Nachricht; Eigenes bekommt dort einen helleren Ton.
    /// </param>
    /// <returns>Ob die Maus auf der Zeile steht und dabei auf welchem Link.</returns>
    public static LineHit Draw(
        ChatEntry entry,
        bool showTimestamp,
        bool showWorld,
        Func<ChatLink, Vector4?> linkColor,
        NameMask? mask = null,
        bool rpColors = true,
        string? speaker = null)
    {
        if (entry.IsDivider)
            return new LineHit(DrawDivider(entry, showTimestamp), null);

        var original = entry;
        entry = mask?.Apply(entry, showWorld) ?? ChatLinks.WithWorldNames(entry, showWorld);

        // Mit verborgenen Namen verriete der aus dem Profil, wer es ist.
        var rpName = speaker is null && mask is not { Enabled: true } ? RpNames?.Of(original) : null;
        if (rpName is { } known)
            entry = entry with { SenderName = known.Name, SenderWorld = null };

        var baseColor = ChatColors.Of(entry.Type);
        if (speaker is not null && entry.Type == XivChatType.TellOutgoing)
            baseColor = Vector4.Lerp(baseColor, Vector4.One, 0.65f);

        // Der Zeitstempel steht für sich: Umbrochene Zeilen rücken bündig unter den Text.
        if (showTimestamp)
            DrawTimestamp(entry, baseColor);

        var line = speaker is null ? ChatLine.Format(entry, showWorld) : ChatLine.Dialog(entry, speaker);
        var links = ChatLinks.ForLine(entry, line, speaker);
        var startsWithSender = links.Count > entry.Links.Count;
        var (segments, highlightColor) = rpColors ? Highlights(entry) : ([], default);
        var highlighted = segments.Any(segment => segment.IsHighlighted);

        // Den Rand des Spiel-Looks kann ImGui nicht selbst zeichnen, dafür braucht es DrawColored.
        if (links.Count == 0 && !Theme.GameLook
            && (!highlighted || !line.EndsWith(entry.Text, StringComparison.Ordinal)))
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, baseColor);

            // TextUnformatted: Spielertext darf nie als Format-String gelesen werden.
            var draw = ImGui.GetWindowDrawList();
            var start = draw.VtxBuffer.Size;
            ImGui.TextUnformatted(line);
            PhraseBrackets.Tint(draw, start, line);
            return new LineHit(IsLineHovered(), null);
        }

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

        var marked = HighlightSegmenter.WithoutMarkers(ChatLinks.Mark(all, links), HiddenMarkers);

        var hovered = DrawColored(
            marked,
            baseColor,
            highlightColor,
            number => number == 1 && startsWithSender && rpName is { Color: { } own }
                ? ProfileStyle.NameColor(own)
                : linkColor(links[number - 1]));
        var lineHovered = IsLineHovered();

        var link = hovered > 0 ? links[hovered - 1] : null;

        // Der Absender steht vorn; unter einem anderen Namen zählt für Aktionen die echte Person.
        if (hovered == 1 && startsWithSender && ChatLinks.SenderOf(original) is { } sender)
        {
            link = sender;
            if (rpName is not null)
                Theme.Tooltip(sender.World is { Length: > 0 } world ? $"{sender.Name} ({world})" : sender.Name);
        }

        return new LineHit(lineHovered, link);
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
    private static bool DrawDivider(ChatEntry entry, bool showTimestamp)
    {
        if (showTimestamp)
            DrawTimestamp(entry, Theme.Muted);

        var scale = ImGuiHelpers.GlobalScale;
        var available = ImGui.GetContentRegionAvail().X;
        var size = ImGui.CalcTextSize(entry.Text);

        // Zu schmal für Linien: nur der Text, notfalls umbrochen.
        if (size.X + 40 * scale > available)
        {
            if (Theme.GameLook)
            {
                DrawColored([new TextSegment(entry.Text, IsHighlighted: false)], Theme.Gold, Theme.Gold);
                return IsLineHovered();
            }

            using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.Gold);
            ImGui.TextUnformatted(entry.Text);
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
    /// <returns>Nummer des Links unter dem Mauszeiger, sonst 0.</returns>
    public static int DrawColored(
        IReadOnlyList<TextSegment> segments,
        Vector4 baseColor,
        Vector4 highlightColor,
        Func<int, Vector4?>? linkColor = null)
    {
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();
        var runs = TextLayout.Wrap(segments, width, text => ImGui.CalcTextSize(text).X);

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
