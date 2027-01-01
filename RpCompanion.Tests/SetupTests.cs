using Newtonsoft.Json;
using RpCompanion.Models;
using RpCompanion.Windows;

namespace RpCompanion.Tests;

/// <summary>Die Ersteinrichtung: wer sie sieht und was sie an den Tabs ändert.</summary>
public static class SetupTests
{
    // So speichert und lädt Dalamud die Konfiguration.
    private static readonly JsonSerializerSettings DalamudJson = new()
    {
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
        TypeNameHandling = TypeNameHandling.Objects,
    };

    public static void Run()
    {
        OnlyOnTheFirstStart();
        SharedByCharacters();
        ChoosingTabs();
        TheLastTabStays();
        TheLastTabStaysWithTheMessenger();
        OwnTabsAreLeftAlone();
        TabsOfAnotherCharacter();
        FontSize();
        Size();
    }

    private static Configuration Start()
    {
        var configuration = Configuration.ForFirstStart();
        configuration.EnsureTabs();
        return configuration;
    }

    private static Configuration Reload(Configuration configuration) =>
        JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(configuration, DalamudJson), DalamudJson)!;

    private static string Names(Configuration configuration) =>
        string.Join(",", configuration.Tabs.Select(tab => tab.Preset == TabPreset.None ? tab.Name : $"{tab.Preset}"));

    private static void OnlyOnTheFirstStart()
    {
        var configuration = Start();
        Check.True("Einrichtung: beim ersten Start", configuration.SetupPending);
        Check.True("Einrichtung: nach einem Abbruch des Spiels noch offen", Reload(configuration).SetupPending);

        configuration.SetupPending = false;
        Check.True("Einrichtung: danach nicht mehr", !Reload(configuration).SetupPending);

        // Wer schon vor dieser Version dabei war, hat sich längst eingerichtet.
        var old = JsonConvert.DeserializeObject<Configuration>("{\"Version\":6,\"ShowTimestamps\":false}", DalamudJson)!;
        old.EnsureTabs();
        Check.True("Einrichtung: nicht nach einem Update", !old.SetupPending);
    }

    private static void SharedByCharacters()
    {
        var configuration = Start();
        var store = new CharacterSettingsStore(configuration);
        store.LogIn(1, "Aria Wind", "Shiva");
        Check.True("Einrichtung: bleibt beim ersten Einloggen offen", configuration.SetupPending);

        configuration.SetupPending = false;
        store.LogIn(2, "Bo Stone", "Odin");
        Check.True("Einrichtung: nicht für jeden Charakter neu", !configuration.SetupPending);
        store.LogIn(1, "Aria Wind", "Shiva");
        Check.True("Einrichtung: auch nicht beim Wechsel zurück", !configuration.SetupPending);
    }

    private static void ChoosingTabs()
    {
        var configuration = Start();
        var tabs = new StarterTabs(configuration);
        Check.Equal("Einrichtung: alle mitgelieferten Tabs", string.Join(",", StarterTabs.Choices), Names(configuration));
        Check.True("Einrichtung: anfangs sind alle da", StarterTabs.Choices.All(tabs.Has));

        // Abgewählt und wieder gewählt ist es derselbe Tab, am selben Platz.
        var group = configuration.Tabs[2];
        group.Channels.Remove(ChatChannelKind.PvpTeam);
        Check.True("Einrichtung: abgewählt", tabs.Toggle(TabPreset.Group) && !tabs.Has(TabPreset.Group));
        Check.True("Einrichtung: noch einer", tabs.Toggle(TabPreset.System));
        Check.Equal("Einrichtung: die übrigen", Names(configuration), "All,Roleplay,Tell,Community");
        Check.True("Einrichtung: wieder gewählt", tabs.Toggle(TabPreset.Group));
        Check.Equal("Einrichtung: an seinem Platz", Names(configuration), "All,Roleplay,Group,Tell,Community");
        Check.True("Einrichtung: samt seinen Kanälen", ReferenceEquals(configuration.Tabs[2], group));
        tabs.Toggle(TabPreset.System);
        Check.Equal("Einrichtung: der letzte ans Ende", Names(configuration), "All,Roleplay,Group,Tell,Community,System");
        tabs.Toggle(TabPreset.All);
        tabs.Toggle(TabPreset.All);
        Check.Equal("Einrichtung: der erste an den Anfang", Names(configuration), "All,Roleplay,Group,Tell,Community,System");

        // Beim nächsten Mal ist ein abgewählter wieder wie mitgeliefert.
        tabs.Toggle(TabPreset.Group);
        tabs = new StarterTabs(configuration);
        tabs.Toggle(TabPreset.Group);
        Check.True("Einrichtung: später ein frischer", configuration.Tabs[2].Channels.Contains(ChatChannelKind.PvpTeam));
    }

    private static void TheLastTabStays()
    {
        var configuration = Start();
        var tabs = new StarterTabs(configuration);
        foreach (var preset in StarterTabs.Choices.Where(preset => preset != TabPreset.Roleplay))
            tabs.Toggle(preset);

        Check.True("Einrichtung: der letzte lässt sich nicht abwählen", !tabs.Toggle(TabPreset.Roleplay));
        configuration.EnsureTabs();
        Check.Equal("Einrichtung: nur RP", Names(configuration), "Roleplay");
    }

    private static void TheLastTabStaysWithTheMessenger()
    {
        var configuration = Start();
        configuration.Messenger = true;
        var tabs = new StarterTabs(configuration);
        foreach (var preset in StarterTabs.Choices.Where(preset => preset is not (TabPreset.Roleplay or TabPreset.Tell)))
            tabs.Toggle(preset);

        // Der Flüster-Tab ist noch da, mit dem Messenger aber nicht zu sehen.
        Check.True("Einrichtung: der letzte sichtbare bleibt", !tabs.Toggle(TabPreset.Roleplay));
        Check.Equal("Einrichtung: RP und das verdeckte Flüstern", Names(configuration), "Roleplay,Tell");

        configuration.Messenger = false;
        Check.True("Einrichtung: ohne Messenger zählt Flüstern wieder", tabs.Toggle(TabPreset.Roleplay));
        Check.Equal("Einrichtung: nur Flüstern", Names(configuration), "Tell");
    }

    private static void OwnTabsAreLeftAlone()
    {
        var configuration = Start();
        var tabs = new StarterTabs(configuration);
        configuration.Tabs[1].Rename("Taverne");
        configuration.Tabs.Add(ChatTab.Tell());
        Check.True("Einrichtung: umbenannt ist es ein eigener", !tabs.Has(TabPreset.Roleplay));

        foreach (var preset in StarterTabs.Choices.Where(tabs.Has))
            tabs.Toggle(preset);
        Check.Equal("Einrichtung: der eigene bleibt allein übrig", Names(configuration), "Taverne");

        tabs.Toggle(TabPreset.Tell);
        Check.Equal("Einrichtung: auch ein doppelter kommt zurück", Names(configuration), "Taverne,Tell,Tell");
    }

    private static void TabsOfAnotherCharacter()
    {
        var configuration = Start();
        var tabs = new StarterTabs(configuration);
        var store = new CharacterSettingsStore(configuration);
        store.LogIn(1, "Aria Wind", "Shiva");
        store.LogIn(2, "Bo Stone", "Odin");
        var group = configuration.Tabs[2];
        tabs.Toggle(TabPreset.Group);

        // Bei einem anderen Charakter kommt nicht der Tab des vorigen zurück.
        store.LogIn(1, "Aria Wind", "Shiva");
        tabs.Toggle(TabPreset.Group);
        tabs.Toggle(TabPreset.Group);
        Check.True("Einrichtung: kein Tab eines anderen Charakters",
            tabs.Has(TabPreset.Group) && configuration.Tabs.All(tab => !ReferenceEquals(tab, group)));
    }

    private static void FontSize()
    {
        var configuration = Start();
        var tabs = new StarterTabs(configuration);
        Check.Equal("Einrichtung: anfangs die übliche Größe", tabs.FontSize, 0);

        tabs.Toggle(TabPreset.System);
        tabs.Toggle(TabPreset.Community);
        tabs.FontSize = 20;
        Check.True("Einrichtung: Größe gilt für alle", configuration.Tabs.All(tab => tab.FontSize == 20));
        tabs.Toggle(TabPreset.System);
        Check.True("Einrichtung: auch für zurückgeholte", configuration.Tabs.All(tab => tab.FontSize == 20));
    }

    private static void Size()
    {
        var (setup, settings) = (SetupWindow.FixedSize, SettingsWindow.FixedSize);
        Check.True("Einrichtung: kleiner als die Einstellungen", setup.X < settings.X && setup.Y < settings.Y);
    }
}
