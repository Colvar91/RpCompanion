using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <param name="Hovered">Die Maus steht auf der Nachricht.</param>
/// <param name="Link">Der Link unter dem Mauszeiger.</param>
public readonly record struct LineHit(bool Hovered, ChatLink? Link);

/// <summary>Zeichnet eine Zeile des Chatverlaufs mit Farben und RP-Hervorhebung.</summary>
public static class ChatMessageRenderer
{
    /// <returns>Ob die Maus auf der Zeile steht und dabei auf welchem Link.</returns>
    public static LineHit Draw(
        ChatEntry entry,
        bool showTimestamp,
        bool showWorld,
        Func<ChatLink, Vector4?> linkColor)
    {
        entry = ChatLinks.WithWorldNames(entry, showWorld);

        // Der Zeitstempel steht für sich: Umbrochene Zeilen rücken bündig unter den Text.
        if (showTimestamp)
        {
            ImGui.TextColored(Theme.Muted, entry.Time.ToString("HH:mm"));
            ImGui.SameLine();
        }

        var line = Format(entry, showWorld);
        var links = ChatLinks.ForLine(entry, line);
        var (segments, highlightColor) = Highlights(entry);
        var highlighted = segments.Any(segment => segment.IsHighlighted);

        if (links.Count == 0 && (!highlighted || !line.EndsWith(entry.Text, StringComparison.Ordinal)))
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, ChatColors.Of(entry.Type));

            // TextUnformatted: Spielertext darf nie als Format-String gelesen werden.
            ImGui.TextUnformatted(line);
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

        var hovered = DrawColored(
            ChatLinks.Mark(all, links),
            ChatColors.Of(entry.Type),
            highlightColor,
            number => linkColor(links[number - 1]));

        return new LineHit(IsLineHovered(), hovered > 0 ? links[hovered - 1] : null);
    }

    private static bool IsLineHovered() => ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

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
            ? (HighlightSegmenter.Actions(entry.Text), ChatColors.Emote)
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
            var color = run.IsHighlighted ? highlighted : normal;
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

            drawList.AddText(position, color, run.Text);
        }

        // Platz im Layout belegen, damit Abstände und Scrollen stimmen.
        ImGui.Dummy(new Vector2(width, lines * lineHeight));
        return hoveredLink;
    }

    private static string Format(ChatEntry entry, bool showWorld)
    {
        var sender = entry.SenderName;
        if (showWorld && sender.Length > 0 && entry.SenderWorld is { Length: > 0 } world)
            sender = $"{sender} ({world})";

        return entry.Type switch
        {
            _ when sender.Length == 0 => entry.Text,
            // Bei Standard-Emotes enthält der Text den Namen bereits.
            XivChatType.StandardEmote => entry.Text,
            XivChatType.CustomEmote => $"{sender} {entry.Text}",
            XivChatType.TellOutgoing => $">> {sender}: {entry.Text}",
            XivChatType.TellIncoming => $"{sender} >> {entry.Text}",
            _ => $"{sender}: {entry.Text}",
        };
    }
}
