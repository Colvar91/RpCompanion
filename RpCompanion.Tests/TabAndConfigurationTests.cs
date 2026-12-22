using Dalamud.Game.Text;
using Newtonsoft.Json;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Tabs, Kanalzuordnung und Speichern der Einstellungen.</summary>
public static class TabAndConfigurationTests
{
    // So speichert und lädt Dalamud die Konfiguration.
    private static readonly JsonSerializerSettings DalamudJson = new()
    {
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
        TypeNameHandling = TypeNameHandling.Objects,
    };

    public static void Run()
    {
        SaveAndLoad();
        Channels();
        SendCommands();
        MessageGap();
        GameOpacity();
    }

    private static Configuration Load(string json)
    {
        var configuration = JsonConvert.DeserializeObject<Configuration>(json, DalamudJson)!;
        configuration.EnsureTabs();
        return configuration;
    }

    private static void SaveAndLoad()
    {
        var original = new Configuration();
        original.EnsureTabs();
        original.Tabs[1].SendCommand = "/em";
        original.Tabs[1].FontSize = 18;
        original.Tabs[1].MessageGap = 8;
        original.GameOpacity = 1f;
        original.Tabs[1].Channels.Remove(ChatChannelKind.Shout);

        // Mehrmals, weil sich Listen beim Laden sonst verdoppeln könnten.
        var json = JsonConvert.SerializeObject(original, Formatting.Indented, DalamudJson);
        for (var round = 0; round < 3; round++)
        {
            var loaded = Load(json);
            Check.Equal("Speichern: Anzahl Tabs", loaded.Tabs.Count, 6);
            Check.Equal("Speichern: Kanäle", loaded.Tabs[1].Channels.Count, 5);
            Check.Equal("Speichern: Sendebefehl", loaded.Tabs[1].SendCommand, "/em");
            Check.Equal("Speichern: Schriftgröße", loaded.Tabs[1].FontSize, 18);
            Check.Equal("Speichern: Abstand zwischen Nachrichten", loaded.Tabs[1].MessageGap, 8);
            Check.Equal("Speichern: Deckkraft im Spiel-Look", loaded.GameOpacity, 1f);
            Check.True("Speichern: berechnete Werte nicht in der Datei",
                !json.Contains("ValidMessageGap") && !json.Contains("GameBackgroundOpacity"));
            Check.Equal("Speichern: Id", loaded.Tabs[1].Id, original.Tabs[1].Id);
            json = JsonConvert.SerializeObject(loaded, Formatting.Indented, DalamudJson);
        }

        var old = Load("{\"Version\":1,\"ShowTimestamps\":false,\"ShowRpNames\":true}");
        Check.Equal("Alte Datei: Standard-Tabs", old.Tabs.Count, 6);
        Check.Equal("Alte Datei: Einstellung bleibt", old.ShowTimestamps, false);
    }

    private static void MessageGap()
    {
        Check.Equal("Abstand: anfangs keiner", new ChatTab().ValidMessageGap(), 0);
        Check.True("Abstand: Standard-Tabs ohne", ChatTab.Defaults().All(tab => tab.MessageGap == 0));

        var old = JsonConvert.DeserializeObject<ChatTab>("{\"Name\":\"RP\",\"Channels\":[]}")!;
        Check.Equal("Abstand: gespeicherte Tabs ohne Angabe", old.ValidMessageGap(), 0);

        Check.Equal("Abstand: eingestellt", new ChatTab { MessageGap = 6 }.ValidMessageGap(), 6);
        Check.Equal("Abstand: zu groß", new ChatTab { MessageGap = 500 }.ValidMessageGap(), ChatTab.MaxMessageGap);
        Check.Equal("Abstand: negativ", new ChatTab { MessageGap = -3 }.ValidMessageGap(), 0);
    }

    private static void GameOpacity()
    {
        // Ohne eigenen Wert wie bisher: 90 % sehen aus wie im Spiel.
        Check.Equal("Spiel-Deckkraft: Vorgabe", MathF.Round(new Configuration().GameBackgroundOpacity(), 3), 0.54f);
        Check.Equal("Spiel-Deckkraft: aus der Fenster-Deckkraft",
            MathF.Round(new Configuration { WindowOpacity = 0.5f }.GameBackgroundOpacity(), 3), 0.3f);
        Check.Equal("Spiel-Deckkraft: ganz schwarz", new Configuration { GameOpacity = 1f }.GameBackgroundOpacity(), 1f);
        Check.Equal("Spiel-Deckkraft: durchsichtig", new Configuration { GameOpacity = 0f }.GameBackgroundOpacity(), 0f);
        Check.Equal("Spiel-Deckkraft: zu groß", new Configuration { GameOpacity = 3f }.GameBackgroundOpacity(), 1f);

        var old = Load("{\"Version\":1,\"WindowOpacity\":0.8}");
        Check.Equal("Spiel-Deckkraft: alte Datei ohne Wert", old.GameOpacity, null);
    }

    private static void Channels()
    {
        var tabs = ChatTab.Defaults().ToList();

        Check.True("Tab Alle: zeigt Kampflog", tabs[0].Shows((XivChatType)41));
        Check.True("Tab RP: zeigt Sagen", tabs[1].Shows(XivChatType.Say));
        Check.True("Tab RP: ohne Flüstern", !tabs[1].Shows(XivChatType.TellIncoming));
        Check.True("Tab Gruppe: weltübergreifend", tabs[2].Shows(XivChatType.CrossParty));
        Check.True("Tab Community: CWLS 8", tabs[4].Shows(XivChatType.CrossLinkShell8));
        Check.Equal("Tab Community: Anzahl", tabs[4].Channels.Count, 18);

        // Der Tab-Editor zählt von Ls1 bzw. Cwls1 an weiter.
        Check.Equal("Reihenfolge LS", ChatChannelKind.Ls1 + 7, ChatChannelKind.Ls8);
        Check.Equal("Reihenfolge CWLS", ChatChannelKind.Cwls1 + 7, ChatChannelKind.Cwls8);

        Check.Equal("Kategorie LS", ChatCategories.Of(XivChatType.Ls3), ChatCategory.Community);
        Check.Equal("Kategorie Echo", ChatCategories.Of(XivChatType.Echo), ChatCategory.System);
    }

    private static void SendCommands()
    {
        Check.Equal("Senden: ohne festen Kanal", SendChannels.Compose("hi", ""), "hi");
        Check.Equal("Senden: fester Kanal", SendChannels.Compose("winkt", "/em"), "/em winkt");
        Check.Equal("Senden: eigener Befehl", SendChannels.Compose("/p hi", "/em"), "/p hi");

        // (char)0xE01E ist ein Symbol der Spielschrift.
        Check.Equal("Kanalname: Symbol davor", SendChannels.CleanLabel($"{(char)0xE01E} Sagen"), "Sagen");
        Check.Equal("Kanalname: Ränder", SendChannels.CleanLabel("  Freie Gesellschaft "), "Freie Gesellschaft");
        Check.Equal("Kanalname: Klammern bleiben", SendChannels.CleanLabel("[1] Taverne"), "[1] Taverne");
        Check.Equal("Kanalname: nur Symbol", SendChannels.CleanLabel($"{(char)0xE01E}"), "");
    }
}
