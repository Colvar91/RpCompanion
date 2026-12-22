using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Chat-Reichweite: welche Kanäle, wer zu weit weg ist und wie Blöcke ihre Entfernung behalten.</summary>
public static class ChatRangeTests
{
    public static void Run()
    {
        Channels();
        Beyond();
        Speaker();
        Blocks();
        Settings();
    }

    private static ChatEntry Say(float? distance, XivChatType type = XivChatType.Say, string name = "Bo Stone") =>
        new(1, DateTime.Now, type, name, "Shiva", "hallo") { Distance = distance };

    private static void Channels()
    {
        foreach (var type in new[]
                 {
                     XivChatType.Say, XivChatType.Yell, XivChatType.Shout,
                     XivChatType.CustomEmote, XivChatType.StandardEmote,
                 })
        {
            Check.True($"Reichweite: gilt für {type}", ChatRange.AppliesTo(type));
        }

        foreach (var type in new[]
                 {
                     XivChatType.Party, XivChatType.TellIncoming, XivChatType.FreeCompany,
                     XivChatType.Ls1, XivChatType.CrossLinkShell1, XivChatType.SystemMessage,
                 })
        {
            Check.True($"Reichweite: nicht für {type}", !ChatRange.AppliesTo(type));
        }
    }

    private static void Beyond()
    {
        Check.True("Reichweite: zu weit weg", ChatRange.IsBeyond(Say(12.5f), 10));
        Check.True("Reichweite: in der Nähe", !ChatRange.IsBeyond(Say(8f), 10));
        Check.True("Reichweite: genau am Rand zählt noch", !ChatRange.IsBeyond(Say(10f), 10));
        Check.True("Reichweite: nicht geladen heißt weit weg", ChatRange.IsBeyond(Say(float.PositiveInfinity), 50));
        Check.True("Reichweite: ohne Messung sichtbar", !ChatRange.IsBeyond(Say(null), 2));
        Check.True("Reichweite: Eigenes sichtbar", !ChatRange.IsBeyond(Say(30f) with { IsOwn = true }, 10));
        Check.True("Reichweite: Ansprache sichtbar", !ChatRange.IsBeyond(Say(30f) with { IsMention = true }, 10));

        // Ein Wert außerhalb des Reglers, etwa von Hand in der Datei geändert.
        Check.True("Reichweite: zu klein wird zum Kleinsten", !ChatRange.IsBeyond(Say(1.5f), 0));
        Check.True("Reichweite: zu groß wird zum Größten", ChatRange.IsBeyond(Say(60f), 500));
    }

    private static void Speaker()
    {
        var say = Say(null) with { SenderWorldId = 21 };
        Check.Equal("Sprecher: Absender", ChatRange.Speaker(say), ("Bo Stone", 21u));

        var emote = new ChatEntry(1, DateTime.Now, XivChatType.StandardEmote, string.Empty, null, "Aria Wind winkt Bo Stone zu.")
        {
            Links = [new PlayerLink(0, 9, "Aria Wind", "Shiva", 7), new PlayerLink(15, 8, "Bo Stone", "Shiva", 7)],
        };
        Check.Equal("Sprecher: Emote ohne Absender, Name vorne", ChatRange.Speaker(emote), ("Aria Wind", 7u));

        var own = emote with { Text = "Du winkst Bo Stone zu.", Links = [new PlayerLink(10, 8, "Bo Stone", "Shiva", 7)] };
        Check.Equal("Sprecher: die Angesprochene zählt nicht", ChatRange.Speaker(own), null);
    }

    private static void Blocks()
    {
        Check.Equal("Block: die kleinere Entfernung", ChatRange.Closer(9f, 4f), 4f);
        Check.Equal("Block: ohne Messung bleibt sichtbar", ChatRange.Closer(null, 40f), null);

        var first = Say(6f) with { Text = new string('a', MessageMerger.FullPartChars) };
        var merged = MessageMerger.Merge(first, Say(14f));
        Check.True("Block: bleibt nach dem Weitergehen sichtbar", !ChatRange.IsBeyond(merged, 10));

        var repeated = Duplicates.Repeat(Say(20f), Say(3f));
        Check.True("Wiederholung: näher gekommen zählt", !ChatRange.IsBeyond(repeated, 10));
    }

    private static void Settings()
    {
        var configuration = new Configuration();
        Check.True("Reichweite: anfangs aus", !configuration.LimitChatRange && !configuration.ShowRangeCircle);
        Check.Equal("Reichweite: Vorgabe", configuration.ChatRangeYalms, ChatRange.Default);
    }
}
