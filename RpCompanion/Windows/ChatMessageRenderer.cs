using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Zeichnet eine Zeile des Chatverlaufs mit Farben und RP-Hervorhebung.</summary>
public static class ChatMessageRenderer
{
    public static void Draw(ChatEntry entry, bool showTimestamp)
    {
        // Der Zeitstempel steht für sich: Umbrochene Zeilen rücken bündig unter den Text.
        if (showTimestamp)
        {
            ImGui.TextColored(Theme.Muted, entry.Time.ToString("HH:mm"));
            ImGui.SameLine();
        }

        var line = Format(entry);
        var (segments, highlightColor) = Highlights(entry);

        if (segments.Any(segment => segment.IsHighlighted)
            && line.EndsWith(entry.Text, StringComparison.Ordinal))
        {
            // Der Name davor bleibt in der Grundfarbe.
            var prefix = new TextSegment(line[..^entry.Text.Length], IsHighlighted: false);
            DrawColored([prefix, .. segments], ChatColors.Of(entry.Type), highlightColor);
            return;
        }

        using var color = ImRaii.PushColor(ImGuiCol.Text, ChatColors.Of(entry.Type));

        // TextUnformatted: Spielertext darf nie als Format-String gelesen werden.
        ImGui.TextUnformatted(line);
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

    /// <summary>Umbrochener Text in zwei Farben.</summary>
    public static void DrawColored(
        IReadOnlyList<TextSegment> segments,
        Vector4 baseColor,
        Vector4 highlightColor)
    {
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();
        var runs = TextLayout.Wrap(segments, width, text => ImGui.CalcTextSize(text).X);

        var drawList = ImGui.GetWindowDrawList();
        var normal = ImGui.GetColorU32(baseColor);
        var highlighted = ImGui.GetColorU32(highlightColor);
        var lines = 1;

        foreach (var run in runs)
        {
            var position = origin + new Vector2(run.X, run.Line * lineHeight);
            drawList.AddText(position, run.IsHighlighted ? highlighted : normal, run.Text);
            lines = Math.Max(lines, run.Line + 1);
        }

        // Platz im Layout belegen, damit Abstände und Scrollen stimmen.
        ImGui.Dummy(new Vector2(width, lines * lineHeight));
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
