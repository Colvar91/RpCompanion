using Dalamud.Game.Text;
using RpCompanion.Localization;

namespace RpCompanion.Models;

/// <summary>
/// Mitgelieferter Tabname, der mit der Sprache wechselt. Wird als Zahl gespeichert:
/// neue Werte nur am Ende anfügen.
/// </summary>
public enum TabPreset
{
    None,
    All,
    Roleplay,
    Group,
    Tell,
    Community,
    System,
    New,
}

/// <summary>Ein vom Nutzer einstellbarer Tab des Chatfensters.</summary>
public sealed class ChatTab
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Vom Nutzer vergebener Name; gilt nur, wenn <see cref="Preset"/> None ist.</summary>
    public string Name { get; set; } = string.Empty;

    public TabPreset Preset { get; set; }

    // Methode statt Eigenschaft, damit sie nicht mitgespeichert wird.
    public string DisplayName()
    {
        if (Preset != TabPreset.None)
            return L.PresetName(Preset);

        return string.IsNullOrWhiteSpace(Name) ? "Tab" : Name;
    }

    public void Rename(string name)
    {
        Name = name;
        Preset = TabPreset.None;
    }

    /// <summary>
    /// Mit dem Messenger steht Geflüstertes nicht mehr im Chat: ohne die Tabs, die sonst nichts
    /// zeigen. Bliebe gar keiner übrig, stehen alle da.
    /// </summary>
    public static IReadOnlyList<ChatTab> WithoutTells(IReadOnlyList<ChatTab> tabs)
    {
        var rest = tabs.Where(tab => !tab.ShowsOnlyTells()).ToList();
        return rest.Count > 0 ? rest : tabs;
    }

    /// <summary>Ob der Tab nur Geflüstertes zeigt. Ohne Auswahl zeigt er alle Kanäle.</summary>
    public bool ShowsOnlyTells() => Channels.Count > 0 && Channels.All(kind => kind == ChatChannelKind.Tell);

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

    /// <summary>Handlungen und Rede einfärben; aus, damit etwa FC oder Gruppe normal bleiben.</summary>
    public bool RpColors { get; set; } = true;

    /// <summary>Größter einstellbarer <see cref="MessageGap"/>.</summary>
    public const int MaxMessageGap = 24;

    /// <summary>
    /// Zusätzlicher Abstand zwischen zwei Nachrichten in Pixeln, 0 = keiner. Damit lassen sich
    /// die Beiträge mehrerer Leute leichter auseinanderhalten.
    /// </summary>
    public int MessageGap { get; set; }

    /// <summary><see cref="MessageGap"/> im erlaubten Bereich, falls die Datei Unsinn enthält.</summary>
    public int ValidMessageGap() => Math.Clamp(MessageGap, 0, MaxMessageGap);

    public bool Shows(XivChatType type) => Channels.Contains(ChatChannels.KindOf(type));

    private static ChatTab Create(TabPreset preset, bool showUnread, params IEnumerable<ChatChannelKind> channels) =>
        new() { Preset = preset, ShowUnread = showUnread, Channels = [.. channels] };

    public static ChatTab Empty() => new() { Preset = TabPreset.New };

    public static ChatTab All() => Create(TabPreset.All, false, Enum.GetValues<ChatChannelKind>());

    public static ChatTab Roleplay() => Create(
        TabPreset.Roleplay,
        true,
        ChatChannelKind.Say, ChatChannelKind.Yell, ChatChannelKind.Shout,
        ChatChannelKind.CustomEmote, ChatChannelKind.StandardEmote, ChatChannelKind.Dice);

    public static ChatTab Group() => Create(
        TabPreset.Group,
        true,
        ChatChannelKind.Party, ChatChannelKind.Alliance, ChatChannelKind.PvpTeam);

    public static ChatTab Tell() => Create(TabPreset.Tell, true, ChatChannelKind.Tell);

    public static ChatTab Community() => Create(
        TabPreset.Community,
        true,
        Enum.GetValues<ChatChannelKind>().Where(
            kind => kind is >= ChatChannelKind.FreeCompany and <= ChatChannelKind.Cwls8));

    public static ChatTab SystemMessages() => Create(
        TabPreset.System, false, ChatChannels.GameMessages.Prepend(ChatChannelKind.Echo));

    public static IEnumerable<ChatTab> Defaults() =>
        [All(), Roleplay(), Group(), Tell(), Community(), SystemMessages()];
}
