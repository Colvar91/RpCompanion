using Newtonsoft.Json;
using RpCompanion.Models;
using RpCompanion.Windows;

namespace RpCompanion.Tests;

/// <summary>Das Aussehen wie der Chat des Spiels: Einstellung und Kanalfarben.</summary>
public static class GameLookTests
{
    public static void Run()
    {
        Setting();
        PerCharacter();
        ChannelColors();
        GameChannels();
    }

    private static void Setting()
    {
        var configuration = new Configuration();
        Check.Equal("Spiel-Look: anfangs aus", configuration.ChatLook(), Look.Standard);

        configuration.CompactLook = true;
        Check.Equal("Spiel-Look: kompakt", configuration.ChatLook(), Look.Compact);

        configuration.GameLook = true;
        Check.Equal("Spiel-Look: hat Vorrang vor kompakt", configuration.ChatLook(), Look.Game);

        configuration.CompactLook = false;
        Check.Equal("Spiel-Look: auch allein", configuration.ChatLook(), Look.Game);

        // Gespeichert wird nur der Schalter, nicht das daraus Abgeleitete.
        var json = JsonConvert.SerializeObject(configuration);
        Check.True("Spiel-Look: Schalter gespeichert", json.Contains("\"GameLook\":true", StringComparison.Ordinal));
        Check.True("Spiel-Look: Abgeleitetes nicht gespeichert", !json.Contains("ChatLook", StringComparison.Ordinal));
        Check.Equal(
            "Spiel-Look: übersteht Speichern",
            JsonConvert.DeserializeObject<Configuration>(json)!.ChatLook(),
            Look.Game);
    }

    private static void PerCharacter()
    {
        var configuration = new Configuration();
        var store = new CharacterSettingsStore(configuration);

        store.LogIn(1);
        configuration.GameLook = true;
        store.LogIn(2);
        configuration.GameLook = false;
        store.LogIn(1);
        Check.Equal("Spiel-Look: je Charakter", configuration.GameLook, true);
        store.LogIn(2);
        Check.Equal("Spiel-Look: der andere behält seinen", configuration.GameLook, false);
    }

    private static void ChannelColors()
    {
        Check.Equal("Kanalfarbe: Sagen", SendChannels.ColorFor("/s"), ChatColor.Speech);
        Check.Equal("Kanalfarbe: Emote", SendChannels.ColorFor("/em"), ChatColor.Emote);
        Check.Equal("Kanalfarbe: Rufen", SendChannels.ColorFor("/y"), ChatColor.Yell);
        Check.Equal("Kanalfarbe: Schreien", SendChannels.ColorFor("/sh"), ChatColor.Shout);
        Check.Equal("Kanalfarbe: Allianz wie Gruppe", SendChannels.ColorFor("/a"), ChatColor.Party);
        Check.Equal("Kanalfarbe: FC", SendChannels.ColorFor("/fc"), ChatColor.FreeCompany);
        Check.Equal("Kanalfarbe: Kontaktkreis", SendChannels.ColorFor("/l3"), ChatColor.Linkshell);
        Check.Equal("Kanalfarbe: Weltenkontaktkreis", SendChannels.ColorFor("/cwl8"), ChatColor.Linkshell);
        Check.Equal("Kanalfarbe: Flüstern", SendChannels.ColorFor("/tell Aria Sol@Shiva"), ChatColor.Tell);
        Check.Equal("Kanalfarbe: unbekannt", SendChannels.ColorFor("/rpchat"), null);
        Check.True(
            "Kanalfarbe: jeder wählbare Kanal hat eine",
            SendChannels.All.All(channel => SendChannels.ColorFor(channel.Command) is not null));
    }

    private static void GameChannels()
    {
        Check.Equal("Spielkanal: Flüstern", SendChannels.ColorOfGameChannel(0), ChatColor.Tell);
        Check.Equal("Spielkanal: Sagen", SendChannels.ColorOfGameChannel(1), ChatColor.Speech);
        Check.Equal("Spielkanal: Gruppe", SendChannels.ColorOfGameChannel(2), ChatColor.Party);
        Check.Equal("Spielkanal: FC", SendChannels.ColorOfGameChannel(6), ChatColor.FreeCompany);
        Check.Equal("Spielkanal: Kontaktkreis", SendChannels.ColorOfGameChannel(19), ChatColor.Linkshell);
        Check.Equal("Spielkanal: unbekannt", SendChannels.ColorOfGameChannel(99), null);
        Check.Equal("Spielkanal: ungültig", SendChannels.ColorOfGameChannel(-1), null);
    }
}
