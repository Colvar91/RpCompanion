using System.Numerics;
using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Die aktuell gültigen Farben für Chatverlauf und Eingabefeld.</summary>
public static class ChatColors
{
    public static readonly Vector4 Error = new(1.00f, 0.45f, 0.45f, 1f);

    /// <summary>Die Auswahl des Nutzers; dieselbe Sammlung wie in den Einstellungen.</summary>
    public static IReadOnlyDictionary<ChatColor, Vector4> Chosen { get; set; } =
        new Dictionary<ChatColor, Vector4>();

    public static Vector4 Emote => Get(ChatColor.Emote);

    public static Vector4 Speech => Get(ChatColor.Speech);

    public static Vector4 Get(ChatColor color) => ChatPalette.Resolve(Chosen, color);

    public static Vector4 Of(XivChatType type) => Get(ChatPalette.KeyFor(type));

    /// <summary>
    /// Rede auch außerhalb von Emotes färben: erst, wenn sie eine eigene Farbe hat. Sonst
    /// würde sie etwa im Gruppenchat plötzlich weiß.
    /// </summary>
    public static bool QuotesEverywhere => Chosen.ContainsKey(ChatColor.MarkerQuote);

    /// <summary>Farbe eines hervorgehobenen Stücks; ohne Zeichen die übergebene.</summary>
    public static Vector4 OfMark(RpMark mark, Vector4 fallback) =>
        ChatPalette.ForMark(mark) is { } key ? Get(key) : fallback;
}
