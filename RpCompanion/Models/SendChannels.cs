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

    /// <summary>
    /// An wen ein begonnenes Flüstern geht, etwa "/tell Aria Wind@Shiva " nach dem Antworten im
    /// Spiel. Null, wenn schon eine Nachricht dahinter steht oder der Name nicht vollständig ist.
    /// </summary>
    public static (string Name, string? World)? TellTarget(string text)
    {
        if (!IsTell(text))
            return null;

        var target = text["/tell ".Length..].Trim();
        var parts = target.Split('@');
        var name = parts[0];
        if (parts.Length > 2 || name.Split(' ') is not [{ Length: > 0 }, { Length: > 0 }])
            return null;

        var world = parts.Length == 2 ? parts[1] : null;
        return world is null || (world.Length > 0 && !world.Contains(' ')) ? (name, world) : null;
    }

    /// <summary>
    /// Zwei Flüsterbefehle für dieselbe Person, einmal mit und einmal ohne Welt: Aus einem Menü
    /// des Spiels kennt man sie nicht immer.
    /// </summary>
    public static bool IsSamePerson(string command, string other) =>
        TellTarget(command) is { } a && TellTarget(other) is { } b
        && a.Name == b.Name && (a.World is null || b.World is null || a.World == b.World);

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
