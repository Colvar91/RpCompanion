using System.Reflection;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Übersetzungen und sprachabhängige Tabnamen.</summary>
public static class LocalizationTests
{
    private static readonly UiLanguage[] Languages =
        [UiLanguage.German, UiLanguage.English, UiLanguage.French, UiLanguage.Japanese];

    public static void Run()
    {
        var before = L.Current;
        EveryTextExists();
        EveryChannelCanBeWritten();
        TabNames();
        OldTabNames();
        L.Current = before;
    }

    private static void EveryTextExists()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;

        foreach (var language in Languages)
        {
            L.Current = language;

            foreach (var property in typeof(L).GetProperties(flags).Where(p => p.PropertyType == typeof(string)))
                Check.True($"Text {property.Name} in {language}", !string.IsNullOrWhiteSpace((string?)property.GetValue(null)));

            // Texte mit Platzhaltern: mit Beispielwerten aufrufen.
            foreach (var method in typeof(L).GetMethods(flags).Where(m => m.ReturnType == typeof(string) && !m.IsSpecialName))
            {
                var arguments = method.GetParameters().Select(parameter => parameter.ParameterType switch
                {
                    var type when type == typeof(int) => (object)7,
                    var type when type == typeof(TabPreset) => TabPreset.All,
                    var type when type == typeof(ChatColor) => ChatColor.System,
                    var type when type.IsEnum => Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1)!,
                    _ => "x",
                }).ToArray();

                Check.True($"Text {method.Name} in {language}", !string.IsNullOrWhiteSpace((string?)method.Invoke(null, arguments)));
            }

            Check.True(
                $"Farbnamen in {language}",
                Enum.GetValues<ChatColor>().All(color => L.ColorName(color) is { Length: > 0 } name && name != "?"));

            Check.True(
                $"Kanalnamen in {language}",
                SendChannels.All.All(channel => channel.Label.Length > 0 && channel.Label != channel.Command));
        }
    }

    /// <summary>In jeden Kanal, den man lesen kann, soll man auch schreiben können.</summary>
    private static void EveryChannelCanBeWritten()
    {
        foreach (var command in SendChannels.All.Select(channel => channel.Command))
        {
            Check.True($"Kanal {command}: Chatbefehl", MessageSplitter.IsChatCommand(command));
            Check.Equal($"Kanal {command}: wird geteilt", MessageSplitter.Split($"{command} {new string('a', 400)} {new string('b', 400)}").Error, null);
        }

        Check.Equal("Kanäle: keiner doppelt", SendChannels.All.DistinctBy(channel => channel.Command).Count(), SendChannels.All.Count);
        Check.Equal("Kanäle: Zahl", SendChannels.All.Count, 25);
    }

    private static void TabNames()
    {
        var tab = ChatTab.All();

        L.Current = UiLanguage.German;
        Check.Equal("Tabname deutsch", tab.DisplayName(), "Alle");
        L.Current = UiLanguage.English;
        Check.Equal("Tabname englisch", tab.DisplayName(), "All");

        tab.Rename("Taverne");
        L.Current = UiLanguage.French;
        Check.Equal("Eigener Name bleibt", tab.DisplayName(), "Taverne");
    }

    private static void OldTabNames()
    {
        var configuration = new Configuration
        {
            Tabs = [new ChatTab { Name = "Flüstern" }, new ChatTab { Name = "Meine Szene" }],
        };
        configuration.EnsureTabs();
        L.Current = UiLanguage.English;

        Check.Equal("Alt: Standardname wird übersetzt", configuration.Tabs[0].DisplayName(), "Tell");
        Check.Equal("Alt: eigener Name bleibt", configuration.Tabs[1].DisplayName(), "Meine Szene");
        Check.Equal("Alt: Version angehoben", configuration.Version, 6);
    }
}
