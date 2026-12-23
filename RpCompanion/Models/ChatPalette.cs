using System.Numerics;
using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Eine einstellbare Farbe. Wird mit Namen gespeichert; Umbenennen verwirft die
/// Auswahl der Nutzer.
/// </summary>
public enum ChatColor
{
    Speech,
    Emote,
    Yell,
    Shout,
    Party,
    Tell,
    FreeCompany,
    Linkshell,
    System,

    // Kampflog; neue Werte nur am Ende anfügen.
    Damage,
    Miss,
    BattleAction,
    BattleItem,
    Healing,
    Buff,
    Debuff,

    // RP-Zeichen; ohne eigene Wahl wie Emotes beziehungsweise Rede.
    MarkerStar,
    MarkerAngle,
    MarkerSquare,
    MarkerQuote,
}

public static class ChatPalette
{
    public static Vector4 Default(ChatColor color) => color switch
    {
        ChatColor.Speech => new(0.97f, 0.97f, 0.97f, 1f),
        ChatColor.Emote => new(1.00f, 0.50f, 0.25f, 1f),
        ChatColor.Yell => new(1.00f, 0.90f, 0.40f, 1f),
        ChatColor.Shout => new(1.00f, 0.65f, 0.40f, 1f),
        ChatColor.Party => new(0.45f, 0.80f, 0.95f, 1f),
        ChatColor.Tell => new(1.00f, 0.65f, 0.80f, 1f),
        ChatColor.FreeCompany or ChatColor.Linkshell => new(0.70f, 0.90f, 0.55f, 1f),
        ChatColor.Damage => new(1.00f, 0.55f, 0.55f, 1f),
        ChatColor.Miss => new(0.58f, 0.58f, 0.58f, 1f),
        ChatColor.BattleAction => new(1.00f, 0.92f, 0.65f, 1f),
        ChatColor.BattleItem => new(0.80f, 0.70f, 1.00f, 1f),
        ChatColor.Healing => new(0.55f, 0.95f, 0.55f, 1f),
        ChatColor.Buff => new(0.55f, 0.85f, 1.00f, 1f),
        ChatColor.Debuff => new(1.00f, 0.68f, 0.40f, 1f),
        _ => new(0.70f, 0.70f, 0.70f, 1f),
    };

    /// <summary>Die vom Nutzer gewählte Farbe, sonst die Vorgabe.</summary>
    public static Vector4 Resolve(IReadOnlyDictionary<ChatColor, Vector4> chosen, ChatColor color) =>
        chosen.TryGetValue(color, out var value) ? value
        : Follows(color) is { } other ? Resolve(chosen, other)
        : Default(color);

    /// <summary>Farben, die ohne eigene Wahl einer anderen folgen.</summary>
    public static ChatColor? Follows(ChatColor color) => color switch
    {
        ChatColor.MarkerStar or ChatColor.MarkerAngle or ChatColor.MarkerSquare => ChatColor.Emote,
        ChatColor.MarkerQuote => ChatColor.Speech,
        _ => null,
    };

    /// <summary>Die Farbe für ein RP-Zeichen.</summary>
    public static ChatColor? ForMark(RpMark mark) => mark switch
    {
        RpMark.Star => ChatColor.MarkerStar,
        RpMark.Angle => ChatColor.MarkerAngle,
        RpMark.Square => ChatColor.MarkerSquare,
        RpMark.Quote => ChatColor.MarkerQuote,
        _ => null,
    };

    /// <summary>Welche Farbe eine Nachricht dieses Kanals bekommt.</summary>
    public static ChatColor KeyFor(XivChatType type) => BattleColor(type) ?? ForChannel(ChatChannels.KindOf(type));

    /// <summary>
    /// Die Arten des Kampflogs, wie das Spiel sie nummeriert. Ohne eigene Farbe (etwa
    /// "Kampf beginnt") gilt die der Systemmeldungen.
    /// </summary>
    private static ChatColor? BattleColor(XivChatType type) => ((int)type & 0x7F) switch
    {
        41 => ChatColor.Damage,
        42 => ChatColor.Miss,
        43 => ChatColor.BattleAction,
        44 => ChatColor.BattleItem,
        45 => ChatColor.Healing,
        46 or 48 => ChatColor.Buff,
        47 or 49 => ChatColor.Debuff,
        _ => null,
    };

    /// <summary>Welche Farbe die Nachrichten eines Kanals haben.</summary>
    public static ChatColor ForChannel(ChatChannelKind kind) => kind switch
    {
        ChatChannelKind.Say => ChatColor.Speech,
        ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote => ChatColor.Emote,
        ChatChannelKind.Yell => ChatColor.Yell,
        ChatChannelKind.Shout => ChatColor.Shout,
        ChatChannelKind.Party or ChatChannelKind.Alliance or ChatChannelKind.PvpTeam => ChatColor.Party,
        ChatChannelKind.Tell => ChatColor.Tell,
        ChatChannelKind.FreeCompany => ChatColor.FreeCompany,

        // Echo und alles, was das Spiel meldet.
        >= ChatChannelKind.Echo => ChatColor.System,

        // Neulingenhilfe und alle Kontaktkreise.
        _ => ChatColor.Linkshell,
    };
}
