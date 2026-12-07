using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>Ein vom Nutzer einstellbarer Tab des Chatfensters.</summary>
public sealed class ChatTab
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "Neuer Tab";

    // Leer initialisiert: Der JSON-Leser ergänzt vorhandene Sammlungen, statt sie zu ersetzen.
    public HashSet<ChatChannelKind> Channels { get; set; } = [];

    /// <summary>
    /// Befehl, mit dem Text ohne eigenen Befehl in diesem Tab gesendet wird, z. B. "/em".
    /// Leer bedeutet: in den aktuellen Kanal des Spiels.
    /// </summary>
    public string SendCommand { get; set; } = string.Empty;

    public bool ShowUnread { get; set; } = true;

    /// <summary>Schriftgröße des Verlaufs in Pixeln, 0 = Standard.</summary>
    public int FontSize { get; set; }

    public bool Shows(XivChatType type) => Channels.Contains(ChatChannels.KindOf(type));

    private static ChatTab Create(string name, bool showUnread, params IEnumerable<ChatChannelKind> channels) =>
        new() { Name = name, ShowUnread = showUnread, Channels = [.. channels] };

    public static ChatTab Empty() => new();

    public static ChatTab All() => Create("Alle", false, Enum.GetValues<ChatChannelKind>());

    public static ChatTab Roleplay() => Create(
        "RP",
        true,
        ChatChannelKind.Say, ChatChannelKind.Yell, ChatChannelKind.Shout,
        ChatChannelKind.CustomEmote, ChatChannelKind.StandardEmote);

    public static ChatTab Group() => Create(
        "Gruppe",
        true,
        ChatChannelKind.Party, ChatChannelKind.Alliance, ChatChannelKind.PvpTeam);

    public static ChatTab Tell() => Create("Flüstern", true, ChatChannelKind.Tell);

    public static ChatTab Community() => Create(
        "Community",
        true,
        Enum.GetValues<ChatChannelKind>().Where(
            kind => kind is >= ChatChannelKind.FreeCompany and <= ChatChannelKind.Cwls8));

    public static ChatTab SystemMessages() => Create("System", false, ChatChannelKind.Echo, ChatChannelKind.System);

    public static IEnumerable<ChatTab> Defaults() =>
        [All(), Roleplay(), Group(), Tell(), Community(), SystemMessages()];
}
