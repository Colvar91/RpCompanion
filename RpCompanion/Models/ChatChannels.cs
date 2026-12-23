using Dalamud.Game.Text;
using RpCompanion.Localization;

namespace RpCompanion.Models;

/// <summary>
/// Ein im Tab auswählbarer Kanal. Wird als Zahl gespeichert: neue Werte nur am Ende anfügen.
/// </summary>
public enum ChatChannelKind
{
    Say,
    Yell,
    Shout,
    CustomEmote,
    StandardEmote,
    Tell,
    Party,
    Alliance,
    PvpTeam,
    FreeCompany,
    NoviceNetwork,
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

    /// <summary>Systemmeldungen, Hinweise der Spielleitung, Ausgaben von Plugins.</summary>
    System,

    Battle,

    /// <summary>Alles Unbekannte, das keine eigene Art hat.</summary>
    Other,

    Error,

    /// <summary>An- und Abmeldungen und Mitteilungen der Gesellschaft und des PvP-Teams.</summary>
    CompanyNotice,

    Loot,
    Experience,

    /// <summary>Handwerk und Sammeln.</summary>
    Crafting,

    Npc,

    /// <summary>Würfeln mit /random.</summary>
    Dice,

    /// <summary>Verkäufe der Gehilfen.</summary>
    Retainer,

    /// <summary>Die regelmäßigen Hinweise der Gruppensuche.</summary>
    PartyFinder,

    /// <summary>Zielmarkierungen in der Gruppe.</summary>
    Signs,

    Orchestrion,
    MessageBook,
    Glamour,
    Alarm,

    /// <summary>Hinweise der Neulingenhilfe, etwa wer sie betritt.</summary>
    NoviceNotice,
}

public static class ChatChannels
{
    public static string LabelOf(ChatChannelKind kind) => kind switch
    {
        ChatChannelKind.Say => L.Say,
        ChatChannelKind.Yell => L.Yell,
        ChatChannelKind.Shout => L.Shout,
        ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote => L.Emote,
        ChatChannelKind.Tell => L.Tell,
        ChatChannelKind.Party => L.Party,
        ChatChannelKind.Alliance => L.Alliance,
        ChatChannelKind.PvpTeam => L.PvpTeam,
        ChatChannelKind.FreeCompany => L.FreeCompany,
        ChatChannelKind.NoviceNetwork => L.NoviceNetwork,
        >= ChatChannelKind.Ls1 and <= ChatChannelKind.Ls8 => L.Linkshell(kind - ChatChannelKind.Ls1 + 1),
        >= ChatChannelKind.Cwls1 and <= ChatChannelKind.Cwls8 =>
            L.CrossWorldLinkshell(kind - ChatChannelKind.Cwls1 + 1),
        ChatChannelKind.Echo => L.Echo,
        ChatChannelKind.System => L.SystemMessages,
        ChatChannelKind.Battle => L.BattleColorsHeading,
        ChatChannelKind.Error => L.ErrorMessages,
        ChatChannelKind.CompanyNotice => L.CompanyNotices,
        ChatChannelKind.Loot => L.LootMessages,
        ChatChannelKind.Experience => L.ExperienceMessages,
        ChatChannelKind.Crafting => L.CraftingMessages,
        ChatChannelKind.Npc => L.NpcMessages,
        ChatChannelKind.Dice => L.DiceMessages,
        ChatChannelKind.Retainer => L.RetainerMessages,
        ChatChannelKind.PartyFinder => L.PartyFinderMessages,
        ChatChannelKind.Signs => L.SignMessages,
        ChatChannelKind.Orchestrion => L.OrchestrionMessages,
        ChatChannelKind.MessageBook => L.MessageBookMessages,
        ChatChannelKind.Glamour => L.GlamourMessages,
        ChatChannelKind.Alarm => L.AlarmMessages,
        ChatChannelKind.NoviceNotice => L.NoviceNotices,
        _ => L.OtherMessages,
    };

    /// <summary>Alles, was das Spiel meldet, in der Reihenfolge der Einstellungen.</summary>
    public static readonly IReadOnlyList<ChatChannelKind> GameMessages =
    [
        ChatChannelKind.System, ChatChannelKind.Error, ChatChannelKind.CompanyNotice, ChatChannelKind.NoviceNotice,
        ChatChannelKind.Battle, ChatChannelKind.Loot, ChatChannelKind.Experience, ChatChannelKind.Crafting,
        ChatChannelKind.Npc, ChatChannelKind.Dice, ChatChannelKind.Retainer, ChatChannelKind.PartyFinder,
        ChatChannelKind.Signs, ChatChannelKind.Alarm, ChatChannelKind.Orchestrion, ChatChannelKind.MessageBook,
        ChatChannelKind.Glamour, ChatChannelKind.Other,
    ];

    /// <summary>Vom Spiel gemeldet, nicht von einem Spieler geschrieben.</summary>
    public static bool IsGameMessage(XivChatType type) =>
        KindOf(type) is ChatChannelKind.System or ChatChannelKind.Battle or ChatChannelKind.Other
            or (>= ChatChannelKind.Error and <= ChatChannelKind.NoviceNotice);

    public static ChatChannelKind KindOf(XivChatType type) => type switch
    {
        XivChatType.Say => ChatChannelKind.Say,
        XivChatType.Yell => ChatChannelKind.Yell,
        XivChatType.Shout => ChatChannelKind.Shout,
        XivChatType.CustomEmote => ChatChannelKind.CustomEmote,
        XivChatType.StandardEmote => ChatChannelKind.StandardEmote,
        XivChatType.TellIncoming or XivChatType.TellOutgoing => ChatChannelKind.Tell,
        XivChatType.Party or XivChatType.CrossParty => ChatChannelKind.Party,
        XivChatType.Alliance => ChatChannelKind.Alliance,
        XivChatType.PvPTeam => ChatChannelKind.PvpTeam,
        XivChatType.FreeCompany => ChatChannelKind.FreeCompany,
        XivChatType.NoviceNetwork => ChatChannelKind.NoviceNetwork,
        XivChatType.Ls1 => ChatChannelKind.Ls1,
        XivChatType.Ls2 => ChatChannelKind.Ls2,
        XivChatType.Ls3 => ChatChannelKind.Ls3,
        XivChatType.Ls4 => ChatChannelKind.Ls4,
        XivChatType.Ls5 => ChatChannelKind.Ls5,
        XivChatType.Ls6 => ChatChannelKind.Ls6,
        XivChatType.Ls7 => ChatChannelKind.Ls7,
        XivChatType.Ls8 => ChatChannelKind.Ls8,
        XivChatType.CrossLinkShell1 => ChatChannelKind.Cwls1,
        XivChatType.CrossLinkShell2 => ChatChannelKind.Cwls2,
        XivChatType.CrossLinkShell3 => ChatChannelKind.Cwls3,
        XivChatType.CrossLinkShell4 => ChatChannelKind.Cwls4,
        XivChatType.CrossLinkShell5 => ChatChannelKind.Cwls5,
        XivChatType.CrossLinkShell6 => ChatChannelKind.Cwls6,
        XivChatType.CrossLinkShell7 => ChatChannelKind.Cwls7,
        XivChatType.CrossLinkShell8 => ChatChannelKind.Cwls8,
        XivChatType.Echo => ChatChannelKind.Echo,
        _ => GameMessageKind(type),
    };

    // In den oberen Bits steht, wen eine Meldung betrifft; die Art sind die unteren sieben.
    private static ChatChannelKind GameMessageKind(XivChatType type) => ((int)type & 0x7F) switch
    {
        // 58 sind die Systemmeldungen des Kampfes.
        >= 41 and <= 49 or 58 => ChatChannelKind.Battle,

        60 => ChatChannelKind.Error,
        69 or 70 or 77 or 78 => ChatChannelKind.CompanyNotice,
        62 or 65 => ChatChannelKind.Loot,
        64 => ChatChannelKind.Experience,
        59 or 66 or 67 => ChatChannelKind.Crafting,
        61 or 68 => ChatChannelKind.Npc,
        74 => ChatChannelKind.Dice,
        71 => ChatChannelKind.Retainer,
        72 => ChatChannelKind.PartyFinder,
        73 => ChatChannelKind.Signs,
        76 => ChatChannelKind.Orchestrion,
        79 => ChatChannelKind.MessageBook,
        54 => ChatChannelKind.Glamour,
        55 => ChatChannelKind.Alarm,
        75 => ChatChannelKind.NoviceNotice,

        // Plugins und Hinweise, System, Spielleiter.
        <= 3 or 57 or (>= 80 and <= 94) => ChatChannelKind.System,

        _ => ChatChannelKind.Other,
    };
}
