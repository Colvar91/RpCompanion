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

    // Eigene Farben für alles, was sich vorher eine teilte; ohne Wahl siehe ChatPalette.Follows.
    GameEmote,
    Alliance,
    PvpTeam,
    NoviceNetwork,
    CrossWorldLinkshell,
    Ls1,
    Ls2,
    Ls3,
    Ls4,
    Ls5,
    Ls6,
    Ls7,
    Ls8,
    Cwls1,
    Cwls2,
    Cwls3,
    Cwls4,
    Cwls5,
    Cwls6,
    Cwls7,
    Cwls8,
    Echo,
    Error,
    CompanyNotice,
    NoviceNotice,
    Loot,
    Experience,
    Crafting,
    Npc,
    Dice,
    Retainer,
    PartyFinder,
    Signs,
    Orchestrion,
    MessageBook,
    Glamour,
    Alarm,
    Other,

    /// <summary>Meldungen zum Kampf ohne eigene Art, etwa "Kampf beginnt".</summary>
    BattleSystem,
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

        // Meldungen des Spiels, angelehnt an dessen Farben, aber gedeckter als die Gespräche.
        ChatColor.Error => new(0.98f, 0.47f, 0.45f, 1f),
        ChatColor.CompanyNotice => new(0.64f, 0.80f, 0.84f, 1f),
        ChatColor.Loot => new(0.92f, 0.89f, 0.62f, 1f),
        ChatColor.Experience => new(0.94f, 0.79f, 0.42f, 1f),
        ChatColor.Crafting => new(0.81f, 0.70f, 0.91f, 1f),
        ChatColor.Npc => new(0.69f, 0.82f, 0.42f, 1f),
        ChatColor.Dice => new(0.80f, 0.73f, 0.58f, 1f),

        _ => Follows(color) is { } other ? Default(other) : new(0.70f, 0.70f, 0.70f, 1f),
    };

    /// <summary>
    /// Die vom Nutzer gewählte Farbe. Ohne eigene Wahl die der Farbe, der sie folgt, wenn er
    /// dort etwas gewählt hat, sonst die Vorgabe.
    /// </summary>
    public static Vector4 Resolve(IReadOnlyDictionary<ChatColor, Vector4> chosen, ChatColor color)
    {
        for (ChatColor? next = color; next is { } key; next = Follows(key))
        {
            if (chosen.TryGetValue(key, out var value))
                return value;
        }

        return Default(color);
    }

    /// <summary>Farben, die ohne eigene Wahl einer anderen folgen; so bleibt eine ältere Wahl gültig.</summary>
    public static ChatColor? Follows(ChatColor color) => color switch
    {
        ChatColor.MarkerStar or ChatColor.MarkerAngle or ChatColor.MarkerSquare => ChatColor.Emote,
        ChatColor.MarkerQuote => ChatColor.Speech,
        ChatColor.GameEmote => ChatColor.Emote,
        ChatColor.Alliance or ChatColor.PvpTeam => ChatColor.Party,
        ChatColor.NoviceNetwork or ChatColor.CrossWorldLinkshell => ChatColor.Linkshell,
        >= ChatColor.Ls1 and <= ChatColor.Ls8 => ChatColor.Linkshell,
        >= ChatColor.Cwls1 and <= ChatColor.Cwls8 => ChatColor.CrossWorldLinkshell,
        >= ChatColor.Echo and <= ChatColor.BattleSystem => ChatColor.System,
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
    /// Die Arten des Kampflogs, wie das Spiel sie nummeriert. Was hier fehlt (etwa
    /// "Kampf beginnt"), hat die Farbe <see cref="ChatColor.BattleSystem"/>.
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
        ChatChannelKind.CustomEmote => ChatColor.Emote,
        ChatChannelKind.StandardEmote => ChatColor.GameEmote,
        ChatChannelKind.Yell => ChatColor.Yell,
        ChatChannelKind.Shout => ChatColor.Shout,
        ChatChannelKind.Party => ChatColor.Party,
        ChatChannelKind.Alliance => ChatColor.Alliance,
        ChatChannelKind.PvpTeam => ChatColor.PvpTeam,
        ChatChannelKind.Tell => ChatColor.Tell,
        ChatChannelKind.FreeCompany => ChatColor.FreeCompany,
        ChatChannelKind.NoviceNetwork => ChatColor.NoviceNetwork,
        >= ChatChannelKind.Ls1 and <= ChatChannelKind.Ls8 => ChatColor.Ls1 + (kind - ChatChannelKind.Ls1),
        >= ChatChannelKind.Cwls1 and <= ChatChannelKind.Cwls8 => ChatColor.Cwls1 + (kind - ChatChannelKind.Cwls1),
        ChatChannelKind.Echo => ChatColor.Echo,
        ChatChannelKind.Battle => ChatColor.BattleSystem,
        ChatChannelKind.Error => ChatColor.Error,
        ChatChannelKind.CompanyNotice => ChatColor.CompanyNotice,
        ChatChannelKind.NoviceNotice => ChatColor.NoviceNotice,
        ChatChannelKind.Loot => ChatColor.Loot,
        ChatChannelKind.Experience => ChatColor.Experience,
        ChatChannelKind.Crafting => ChatColor.Crafting,
        ChatChannelKind.Npc => ChatColor.Npc,
        ChatChannelKind.Dice => ChatColor.Dice,
        ChatChannelKind.Retainer => ChatColor.Retainer,
        ChatChannelKind.PartyFinder => ChatColor.PartyFinder,
        ChatChannelKind.Signs => ChatColor.Signs,
        ChatChannelKind.Orchestrion => ChatColor.Orchestrion,
        ChatChannelKind.MessageBook => ChatColor.MessageBook,
        ChatChannelKind.Glamour => ChatColor.Glamour,
        ChatChannelKind.Alarm => ChatColor.Alarm,
        ChatChannelKind.Other => ChatColor.Other,
        _ => ChatColor.System,
    };
}
