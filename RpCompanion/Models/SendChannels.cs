using System.Globalization;
using RpCompanion.Localization;

namespace RpCompanion.Models;

/// <summary>Ein Kanal, in den man schreiben kann.</summary>
/// <param name="Command">Chatbefehl des Spiels.</param>
/// <param name="CanSwitchGameChannel">
/// Falsch für Befehle wie /em, die nur zusammen mit Text funktionieren.
/// </param>
public sealed record SendChannel(string Command, bool CanSwitchGameChannel = true)
{
    public string Label => SendChannels.LabelFor(Command);
}

public static class SendChannels
{
    public static readonly IReadOnlyList<SendChannel> All =
    [
        new("/s"),
        new("/em", CanSwitchGameChannel: false),
        new("/y"),
        new("/sh"),
        new("/p"),
        new("/a"),
        new("/fc"),
        .. Enumerable.Range(1, 8).Select(i => new SendChannel($"/l{i}")),
        .. Enumerable.Range(1, 8).Select(i => new SendChannel($"/cwl{i}")),
    ];

    /// <summary>Ein Befehl, der an eine bestimmte Person flüstert.</summary>
    public static bool IsTell(string command) => command.StartsWith("/tell ", StringComparison.Ordinal);

    public static string LabelFor(string command) => command switch
    {
        _ when IsTell(command) => L.PresetName(TabPreset.Tell),
        "/s" => L.Say,
        "/em" => L.Emote,
        "/y" => L.Yell,
        "/sh" => L.Shout,
        "/p" => L.Party,
        "/a" => L.Alliance,
        "/fc" => L.FreeCompany,
        _ when command.StartsWith("/cwl", StringComparison.Ordinal) && int.TryParse(command[4..], out var number)
            => L.CrossWorldLinkshell(number),
        _ when command.StartsWith("/l", StringComparison.Ordinal) && int.TryParse(command[2..], out var number)
            => L.Linkshell(number),
        _ => command,
    };

    /// <summary>Die Farbe des Kanals, in den ein Befehl schreibt; null bei unbekannten Befehlen.</summary>
    public static ChatColor? ColorFor(string command) => command switch
    {
        _ when IsTell(command) => ChatColor.Tell,
        "/s" => ChatColor.Speech,
        "/em" => ChatColor.Emote,
        "/y" => ChatColor.Yell,
        "/sh" => ChatColor.Shout,
        "/p" or "/a" => ChatColor.Party,
        "/fc" => ChatColor.FreeCompany,
        _ when command.StartsWith("/cwl", StringComparison.Ordinal) || command.StartsWith("/l", StringComparison.Ordinal)
            => ChatColor.Linkshell,
        _ => null,
    };

    /// <summary>
    /// Die Farbe des Kanals, den das Spiel gerade zum Schreiben gewählt hat, nach seiner
    /// Nummerierung: 0 Flüstern, 1 Sagen, 2 Gruppe, 3 Allianz, 4 Rufen, 5 Schreien, 6 FC,
    /// 7 PvP-Team, ab 8 Neulingenhilfe und Kontaktkreise.
    /// </summary>
    public static ChatColor? ColorOfGameChannel(int channel) => channel switch
    {
        0 => ChatColor.Tell,
        1 => ChatColor.Speech,
        2 or 3 or 7 => ChatColor.Party,
        4 => ChatColor.Yell,
        5 => ChatColor.Shout,
        6 => ChatColor.FreeCompany,
        >= 8 and <= 26 => ChatColor.Linkshell,
        _ => null,
    };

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
