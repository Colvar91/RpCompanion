using System.Numerics;
using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Farben für Chatverlauf und Eingabefeld.</summary>
public static class ChatColors
{
    public static readonly Vector4 Emote = new(1.00f, 0.50f, 0.25f, 1f);
    public static readonly Vector4 Speech = new(0.97f, 0.97f, 0.97f, 1f);
    public static readonly Vector4 Error = new(1.00f, 0.45f, 0.45f, 1f);

    public static Vector4 Of(XivChatType type) => type switch
    {
        XivChatType.Yell => new Vector4(1.00f, 0.90f, 0.40f, 1f),
        XivChatType.Shout => new Vector4(1.00f, 0.65f, 0.40f, 1f),
        XivChatType.CustomEmote or XivChatType.StandardEmote => Emote,
        _ => ChatCategories.Of(type) switch
        {
            ChatCategory.Roleplay => Speech,
            ChatCategory.Group => new Vector4(0.45f, 0.80f, 0.95f, 1f),
            ChatCategory.Tell => new Vector4(1.00f, 0.65f, 0.80f, 1f),
            ChatCategory.Community => new Vector4(0.70f, 0.90f, 0.55f, 1f),
            _ => new Vector4(0.70f, 0.70f, 0.70f, 1f),
        },
    };
}
