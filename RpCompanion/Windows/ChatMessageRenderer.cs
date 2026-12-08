using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Zeichnet eine Zeile des Chatverlaufs mit Farben und RP-Hervorhebung.</summary>
public static class ChatMessageRenderer
{
    /// <returns>Der Gegenstandslink unter dem Mauszeiger, sonst null.</returns>
    public static ItemLink? Draw(ChatEntry entry, bool showTimestamp, Func<ItemLink, Vector4> linkColor)
    {
        // Der Zeitstempel steht für sich: Umbrochene Zeilen rücken bündig unter den Text.
        if (showTimestamp)
        {
            ImGui.TextColored(Theme.Muted, entry.Time.ToString("HH:mm"));
            ImGui.SameLine();
        }

        var line = Format(entry);
        var (segments, highlightColor) = Highlights(entry);

        if ((entry.Links.Count > 0 || segments.Any(segment => segment.IsHighlighted))
            && line.EndsWith(entry.Text, StringComparison.Ordinal))
        {
            if (segments.Count == 0)
                segments = [new TextSegment(entry.Text, IsHighlighted: false)];

            // Der Name davor bleibt in der Grundfarbe.
            var prefix = new TextSegment(line[..^entry.Text.Length], IsHighlighted: false);
            var hovered = DrawColored(
                [prefix, .. ItemLinks.Mark(segments, entry.Links)],
                ChatColors.Of(entry.Type),
                highlightColor,
                link => linkColor(entry.Links[link - 1]));

            return hovered > 0 ? entry.Links[hovered - 1] : null;
        }

        using var color = ImRaii.PushColor(ImGuiCol.Text, ChatColors.Of(entry.Type));

        // TextUnformatted: Spielertext darf nie als Format-String gelesen werden.
        ImGui.TextUnformatted(line);
        return null;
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
            ? (HighlightSegmenter.Actions(entry.Text), ChatColors.Emote)
            : ([], default);
    }

    /// <summary>Umbrochener Text in zwei Farben; Links bekommen ihre eigene.</summary>
    /// <returns>Nummer des Links unter dem Mauszeiger, sonst 0.</returns>
    public static int DrawColored(
        IReadOnlyList<TextSegment> segments,
        Vector4 baseColor,
        Vector4 highlightColor,
        Func<int, Vector4>? linkColor = null)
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
        var windowHovered = ImGui.IsWindowHovered();

        foreach (var run in runs)
        {
            var position = origin + new Vector2(run.X, run.Line * lineHeight);
            var color = run.IsHighlighted ? highlighted : normal;
            lines = Math.Max(lines, run.Line + 1);

            if (run.Link > 0 && linkColor is not null)
            {
                color = ImGui.GetColorU32(linkColor(run.Link));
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

    private static string Format(ChatEntry entry)
    {
        var sender = entry.SenderName;
        if (sender.Length > 0 && entry.SenderWorld is { Length: > 0 } world)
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
