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
        _ => new(0.70f, 0.70f, 0.70f, 1f),
    };

    /// <summary>Die vom Nutzer gewählte Farbe, sonst die Vorgabe.</summary>
    public static Vector4 Resolve(IReadOnlyDictionary<ChatColor, Vector4> chosen, ChatColor color) =>
        chosen.TryGetValue(color, out var value) ? value : Default(color);

    /// <summary>Welche Farbe eine Nachricht dieses Kanals bekommt.</summary>
    public static ChatColor KeyFor(XivChatType type) => ChatChannels.KindOf(type) switch
    {
        ChatChannelKind.Say => ChatColor.Speech,
        ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote => ChatColor.Emote,
        ChatChannelKind.Yell => ChatColor.Yell,
        ChatChannelKind.Shout => ChatColor.Shout,
        ChatChannelKind.Party or ChatChannelKind.Alliance or ChatChannelKind.PvpTeam => ChatColor.Party,
        ChatChannelKind.Tell => ChatColor.Tell,
        ChatChannelKind.FreeCompany => ChatColor.FreeCompany,
        ChatChannelKind.Echo or ChatChannelKind.System => ChatColor.System,

        // Neulingenhilfe und alle Kontaktkreise.
        _ => ChatColor.Linkshell,
    };
}
