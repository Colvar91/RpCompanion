using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Werbung für Gil und Carries erkennen, ohne normale Nachrichten zu treffen.</summary>
public static class AdvertFilterTests
{
    public static void Run()
    {
        string[] adverts =
        [
            "------ Buy @ Sell cheap Gi| 10mins FAST-- looooK=2.2 e'UR------ XYZGOLD,COM ------NskkwP3",
            "------looooK=2.2 eu'R------ |arge stock, 10min$---- XYZGOLD.COM      -ycay1isT",
            "CHEAP GIL fast delivery, only 3$ per million",
            "B U Y  cheap G I L at X Y Z G O L D . C O M fast",
            "ｃｈｅａｐ ｇｉｌ ｆａｓｔ ｘｙｚｇｏｌｄ．ｃｏｍ",
            "Gambling & XIV Ultimate / Raid / Trial Carries  - Weekly Giveaways - VIP daily gil & more! DISCORD.GG/XYZDICE & Website @ XYZCARRY.COM",
            "Savage carries, weekly giveaways! discord.gg/xyzdice",
            "Gambling, VIP daily gil & more @ XYZCARRY.COM",
        ];

        string[] normal =
        [
            "Verkaufe Materia für 50k Gil, schreibt mich an",
            "Does anyone sell cheap crafting mats? Paying in gil",
            "Our tavern sells drinks for 500 gil! More at silverstag.com",
            "Kommissionen ab 5€, mehr auf meinekunst.com",
            "Ich schenke dir mein Gold, sagt sie leise.",
            "Sure, come with me, we can buy it fast.",
            "Venue open tonight! aria.carrd.co - first drink free",
            "Casino night! Gambling, VIP lounge and weekly giveaways, win 5m gil! discord.gg/silverstag",
            "Raid giveaways tonight, she carries the VIP drinks. discord.gg/silverstag",
            "Static for savage raids, no carries please. discord.gg/silverstag",
            "Can someone carry me through the extreme trial? Paying in gil",
            "LF 2 European crafters, I buy mats with gil",
        ];

        foreach (var text in adverts)
            Check.True($"Werbung erkannt: {text}", AdvertFilter.IsAdvert(XivChatType.Shout, text));

        foreach (var text in normal)
            Check.True($"Werbung nicht verdächtigt: {text}", !AdvertFilter.IsAdvert(XivChatType.Shout, text));

        Check.True("Werbung: auch geflüstert", AdvertFilter.IsAdvert(XivChatType.TellIncoming, adverts[0]));
        Check.True("Werbung: Gruppe bleibt unangetastet", !AdvertFilter.IsAdvert(XivChatType.Party, adverts[0]));

        Check.Equal("Eingabe vom Spiel: Ziel vor den Entwurf", GamePlaceholders.Insert("hallo", "/tell A B "), "/tell A B hallo");
        Check.Equal("Eingabe vom Spiel: Befehl ersetzt", GamePlaceholders.Insert("hallo", "/"), "/");
        Check.Equal("Eingabe vom Spiel: Link hängt an", GamePlaceholders.Insert("hallo", "<item>"), "hallo <item>");
    }
}

/// <summary>Steuerbefehle für ACT erkennen, ohne echte Nachrichten zu treffen.</summary>
public static class ActCommandTests
{
    public static void Run()
    {
        foreach (var text in new[] { "end", "End", " end " })
            Check.True($"ACT-Ende: \"{text}\"", ActCommands.IsEncounterEnd(XivChatType.Echo, text));

        Check.True("ACT-Ende: nicht in Sagen", !ActCommands.IsEncounterEnd(XivChatType.Say, "end"));
        Check.True("ACT-Ende: nicht in der Gruppe", !ActCommands.IsEncounterEnd(XivChatType.Party, "end"));
        Check.True("ACT-Ende: längeres Echo bleibt", !ActCommands.IsEncounterEnd(XivChatType.Echo, "end of the dungeon"));
        Check.True("ACT-Ende: anderes Echo bleibt", !ActCommands.IsEncounterEnd(XivChatType.Echo, "[Wrath] Welcome"));
    }
}
