using System.Globalization;

namespace RpCompanion.Models;

/// <summary>Ein Kanal, in den man schreiben kann.</summary>
/// <param name="Label">Anzeigename.</param>
/// <param name="Command">Chatbefehl des Spiels.</param>
/// <param name="CanSwitchGameChannel">
/// Falsch für Befehle wie /em, die nur zusammen mit Text funktionieren.
/// </param>
public sealed record SendChannel(string Label, string Command, bool CanSwitchGameChannel = true);

public static class SendChannels
{
    public static readonly IReadOnlyList<SendChannel> All =
    [
        new("Sagen", "/s"),
        new("Emote", "/em", CanSwitchGameChannel: false),
        new("Rufen", "/y"),
        new("Schreien", "/sh"),
        new("Gruppe", "/p"),
        new("Allianz", "/a"),
        new("Freie Gesellschaft", "/fc"),
        .. Enumerable.Range(1, 8).Select(i => new SendChannel($"Kontaktkreis {i}", $"/l{i}")),
        .. Enumerable.Range(1, 8).Select(i => new SendChannel($"Weltübergr. Kontaktkreis {i}", $"/cwl{i}")),
    ];

    public static string LabelFor(string command) =>
        All.FirstOrDefault(channel => channel.Command == command)?.Label ?? command;

    /// <summary>
    /// Säubert den Kanalnamen, wie ihn das Spiel liefert: Am Rand können Symbole der
    /// Spielschrift und Leerzeichen stehen, die nur eine Lücke im Knopf hinterlassen.
    /// </summary>
    public static string CleanLabel(string label)
    {
        var start = 0;
        var end = label.Length;

        while (start < end && IsFiller(label[start]))
            start++;
        while (end > start && IsFiller(label[end - 1]))
            end--;

        return label[start..end];

        static bool IsFiller(char c) =>
            char.IsWhiteSpace(c) || char.IsControl(c) || char.GetUnicodeCategory(c)
                is UnicodeCategory.PrivateUse or UnicodeCategory.Format;
    }

    /// <summary>Der tatsächlich zu sendende Text; eigene Befehle des Nutzers haben Vorrang.</summary>
    public static string Compose(string input, string tabCommand) =>
        tabCommand.Length == 0 || input.StartsWith('/') ? input : $"{tabCommand} {input}";
}
