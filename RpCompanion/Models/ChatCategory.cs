using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>Grobe Einteilung der Kanäle, bestimmt Farben und Hervorhebung.</summary>
public enum ChatCategory
{
    Roleplay,
    Group,
    Tell,
    Community,
    System,
}

public static class ChatCategories
{
    public static ChatCategory Of(XivChatType type) => ChatChannels.KindOf(type) switch
    {
        ChatChannelKind.Say or ChatChannelKind.Yell or ChatChannelKind.Shout
            or ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote => ChatCategory.Roleplay,

        ChatChannelKind.Party or ChatChannelKind.Alliance or ChatChannelKind.PvpTeam => ChatCategory.Group,

        ChatChannelKind.Tell => ChatCategory.Tell,

        ChatChannelKind.Echo or ChatChannelKind.System or ChatChannelKind.Battle or ChatChannelKind.Other =>
            ChatCategory.System,

        // Freie Gesellschaft, Neulingenhilfe und alle Kontaktkreise.
        _ => ChatCategory.Community,
    };
}
