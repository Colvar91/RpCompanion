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

    /// <summary>Alles Übrige: Systemmeldungen, Kampflog und so weiter.</summary>
    System,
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
        _ => L.SystemAndOther,
    };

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
        _ => ChatChannelKind.System,
    };
}
