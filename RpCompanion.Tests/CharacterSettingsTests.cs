using System.Numerics;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Jeder Charakter hat von selbst eigene Einstellungen, ohne dass sich etwas vermischt.</summary>
public static class CharacterSettingsTests
{
    // So speichert und lädt Dalamud die Konfiguration.
    private static readonly JsonSerializerSettings DalamudJson = new()
    {
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
        TypeNameHandling = TypeNameHandling.Objects,
    };

    private const ulong Aria = 18_014_398_509_481_985;
    private const ulong Bo = 18_014_398_509_481_986;

    public static void Run()
    {
        ExistingSettings();
        EveryCharacterKeepsItsOwn();
        EverySettingIsIncluded();
        SavingAndLoading();
        OldAndBrokenSettings();
        CopyToOthers();
    }

    private static void CopyToOthers()
    {
        var (configuration, store) = Start();
        store.CopyToOthers();
        Check.Equal("Übertragen: ohne Charakter passiert nichts", configuration.Characters.Count, 0);

        configuration.MentionWords = "Ari";
        store.LogIn(Aria);
        Check.Equal("Übertragen: niemand sonst da", store.OtherCount, 0);

        store.LogIn(Bo);
        configuration.MentionWords = "Bobo";
        store.LogIn(Aria);
        Check.Equal("Übertragen: einer sonst da", store.OtherCount, 1);

        configuration.CompactLook = true;
        configuration.Tabs.RemoveRange(1, 5);
        configuration.Tabs[0].Rename("Für alle");
        store.CopyToOthers();
        Check.Equal("Übertragen: die eigenen bleiben", configuration.MentionWords, "Ari");

        store.LogIn(Bo);
        Check.Equal("Übertragen: Aussehen", configuration.CompactLook, true);
        Check.Equal("Übertragen: Tabs", configuration.Tabs.Single().DisplayName(), "Für alle");
        Check.Equal("Übertragen: eigene Namen bleiben", configuration.MentionWords, "Bobo");

        // Danach geht wieder jeder seinen eigenen Weg.
        configuration.Tabs[0].Rename("Nur Bo");
        store.LogIn(Aria);
        Check.Equal("Übertragen: keine gemeinsamen Objekte", configuration.Tabs.Single().DisplayName(), "Für alle");

        // Ohne gespeicherte Namen dürfen nicht die fremden erscheinen.
        configuration.Characters.Single(entry => entry.ContentId == Bo).Settings.Remove(nameof(Configuration.MentionWords));
        store.CopyToOthers();
        store.LogIn(Bo);
        Check.Equal("Übertragen: fremde Namen nie", configuration.MentionWords, "");
    }

    private static (Configuration Configuration, CharacterSettingsStore Store) Start(Configuration? configuration = null)
    {
        configuration ??= new Configuration();
        configuration.EnsureTabs();
        var store = new CharacterSettingsStore(configuration);

        // Wie im Plugin: nach dem Wechsel umstellen und speichern.
        store.Switched += configuration.EnsureTabs;
        store.Switched += store.Store;
        return (configuration, store);
    }

    private static Configuration Read(string json) => JsonConvert.DeserializeObject<Configuration>(json, DalamudJson)!;

    private static void ExistingSettings()
    {
        // Auch Angaben aus einer nie veröffentlichten Fassung dürfen das Laden nicht stören.
        var (configuration, store) = Start(Read(
            "{\"Version\":4,\"ShowTimestamps\":false,\"Profiles\":[{\"$type\":\"RpCompanion.Models.SettingsProfile, RpCompanion\",\"Name\":\"x\"}],"
            + "\"Tabs\":[{\"Name\":\"Mein Tab\",\"Channels\":[0]}]}"));

        store.Store();
        Check.Equal("Charakter: vor dem ersten Einloggen nichts gemerkt", configuration.Characters.Count, 0);

        store.LogIn(Aria);
        Check.Equal("Charakter: der erste behält die bisherigen Einstellungen", configuration.ShowTimestamps, false);
        Check.Equal("Charakter: und die bisherigen Tabs", configuration.Tabs.Single().Name, "Mein Tab");
        Check.Equal("Charakter: ab jetzt gemerkt", configuration.Characters.Count, 1);

        var switched = 0;
        store.Switched += () => switched++;
        store.LogIn(Aria);
        store.LogIn(0);
        Check.Equal("Charakter: derselbe oder keiner ändert nichts", switched, 0);
    }

    private static void EveryCharacterKeepsItsOwn()
    {
        var (configuration, store) = Start();
        configuration.MentionWords = "Ari";
        store.LogIn(Aria);

        store.LogIn(Bo);
        Check.Equal("Charakter: neuer übernimmt die letzten", configuration.MentionWords, "Ari");

        configuration.MentionWords = "Bobo";
        configuration.CompactLook = true;
        configuration.Tabs.RemoveRange(1, configuration.Tabs.Count - 1);
        configuration.Tabs[0].Rename("Nur einer");
        configuration.Colors[ChatColor.Emote] = new Vector4(0.1f, 0.2f, 0.3f, 1);
        configuration.HiddenMarkers.Add(RpMark.Star);

        store.LogIn(Aria);
        Check.Equal("Charakter: Aria hat ihre Namen", configuration.MentionWords, "Ari");
        Check.Equal("Charakter: Aria hat ihr Aussehen", configuration.CompactLook, false);
        Check.Equal("Charakter: Aria hat ihre Tabs", configuration.Tabs.Count, 6);
        Check.Equal("Charakter: Aria ohne fremde Farbe", configuration.Colors.Count, 0);
        Check.Equal("Charakter: Aria ohne verborgene Zeichen", configuration.HiddenMarkers.Count, 0);

        store.LogIn(Bo);
        Check.Equal("Charakter: Bo hat seine Namen", configuration.MentionWords, "Bobo");
        Check.Equal("Charakter: Bo hat seinen Tab", configuration.Tabs.Single().DisplayName(), "Nur einer");
        Check.Equal("Charakter: Bo hat seine Farbe", configuration.Colors[ChatColor.Emote], new Vector4(0.1f, 0.2f, 0.3f, 1));
        Check.True("Charakter: Bo hat seine Zeichen", configuration.HiddenMarkers.SetEquals([RpMark.Star]));

        // Änderungen des einen dürfen nie beim anderen landen.
        configuration.Tabs[0].Rename("Geändert");
        configuration.Language = UiLanguage.French;
        store.LogIn(Aria);
        Check.True("Charakter: Tabs sind getrennte Objekte", configuration.Tabs.All(tab => tab.DisplayName() != "Geändert"));
        Check.Equal("Charakter: Sprache gilt für alle", configuration.Language, UiLanguage.French);
        Check.Equal("Charakter: je einmal gemerkt", configuration.Characters.Count, 2);
    }

    private static void EverySettingIsIncluded()
    {
        string[] shared = [nameof(Configuration.Characters), nameof(Configuration.ActiveCharacter), nameof(Configuration.Language)];
        var expected = typeof(Configuration).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name).Except(shared).Order();

        var (configuration, store) = Start();
        store.LogIn(Aria);
        Check.Equal("Charakter: jede Einstellung gemerkt",
            string.Join(",", configuration.Characters[0].Settings.Properties().Select(property => property.Name).Order()),
            string.Join(",", expected));
    }

    private static void SavingAndLoading()
    {
        var (configuration, store) = Start();
        store.LogIn(Aria);
        store.LogIn(Bo);
        configuration.MaxChatMessages = 777;
        configuration.Tabs[0].RpColors = false;
        store.Store();

        // Zweimal, damit auch der Weg über eine geladene Datei stimmt.
        for (var round = 0; round < 2; round++)
        {
            (configuration, store) = Start(Read(JsonConvert.SerializeObject(configuration, DalamudJson)));
            store.LogIn(Bo);
            Check.Equal("Charakter: Wert nach dem Laden", configuration.MaxChatMessages, 777);

            store.LogIn(Aria);
            Check.Equal("Charakter: anderer nach dem Laden", configuration.MaxChatMessages, 500);
            Check.Equal("Charakter: dessen Tabs nach dem Laden", configuration.Tabs.Count, 6);

            store.LogIn(Bo);
            Check.Equal("Charakter: zurück nach dem Laden", configuration.MaxChatMessages, 777);
            Check.Equal("Charakter: Tab-Schalter nach dem Laden", configuration.Tabs[0].RpColors, false);
        }
    }

    private static void OldAndBrokenSettings()
    {
        var (configuration, store) = Start();
        store.LogIn(Bo);
        store.LogIn(Aria);
        configuration.MaxChatMessages = 900;
        configuration.CompactLook = true;

        // Lange nicht angemeldet: Angaben fehlen, Kanäle noch zusammengefasst.
        var bo = configuration.Characters.Single(entry => entry.ContentId == Bo);
        bo.Settings = JObject.Parse(
            "{\"Version\":3,\"ShowTimestamps\":false,\"MaxChatMessages\":\"kaputt\",\"Tabs\":[{\"Name\":\"A\",\"Channels\":[28]}],\"Gibtsnicht\":1}");
        store.LogIn(Bo);
        Check.Equal("Alte Angaben: Wert gilt", configuration.ShowTimestamps, false);
        Check.Equal("Alte Angaben: Fehlendes bekommt die Vorgabe", configuration.CompactLook, false);
        Check.Equal("Alte Angaben: Unlesbares bekommt die Vorgabe", configuration.MaxChatMessages, 500);
        Check.True("Alte Angaben: Kanäle werden aufgeteilt",
            configuration.Tabs[0].Channels.Contains(ChatChannelKind.CompanyNotice));

        store.LogIn(Aria);
        bo.Settings = [];
        store.LogIn(Bo);
        Check.Equal("Leere Angaben: Standard-Tabs", configuration.Tabs.Count, 6);
    }
}
