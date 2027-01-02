using System.Numerics;
using Dalamud.Configuration;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion;

/// <summary>
/// Plugin-Einstellungen. Dalamud serialisiert sie als JSON nach
/// %APPDATA%\XIVLauncher\pluginConfigs\RpCompanion.json.
/// </summary>
[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>
    /// Die Einstellungen je Charakter, siehe <see cref="CharacterSettingsStore"/>. Die übrigen
    /// hier gehören zum zuletzt angemeldeten.
    /// </summary>
    [SharedByCharacters]
    public List<CharacterSettings> Characters { get; set; } = [];

    /// <summary>Nummer des zuletzt angemeldeten Charakters, 0 vor dem ersten.</summary>
    [SharedByCharacters]
    public ulong ActiveCharacter { get; set; }

    /// <summary>Sprache der Oberfläche.</summary>
    [SharedByCharacters]
    public UiLanguage Language { get; set; } = UiLanguage.Auto;

    /// <summary>
    /// Die Ersteinrichtung steht noch aus, siehe <see cref="ForFirstStart"/>. Wer das Plugin
    /// schon vorher hatte, hat diese Angabe nicht und wird nicht danach gefragt.
    /// </summary>
    [SharedByCharacters]
    public bool SetupPending { get; set; }

    /// <summary>
    /// Der Legasthenie-Modus. Ihn gibt es nur auf Deutsch, siehe <see cref="UsesDyslexiaMode"/>.
    /// Er gilt dem Menschen und nicht der Figur, deshalb für alle Charaktere.
    /// </summary>
    [SharedByCharacters]
    public bool DyslexiaMode { get; set; }

    /// <summary>Im Legasthenie-Modus: falsch Geschriebenes unterstreichen und verbessern.</summary>
    [SharedByCharacters]
    public bool SpellingHelp { get; set; } = true;

    /// <summary>Im Legasthenie-Modus: die gewählte Schrift etwas größer und mit mehr Abstand.</summary>
    [SharedByCharacters]
    public bool EasyReading { get; set; } = true;

    /// <summary>Wörter, die die Rechtschreibhilfe als richtig gelten lässt, mit Komma getrennt.</summary>
    [SharedByCharacters]
    public string OwnWords { get; set; } = string.Empty;

    /// <summary>Ob der Modus gerade wirkt. In einer anderen Sprache ruht er und merkt sich seine Schalter.</summary>
    public bool UsesDyslexiaMode() => DyslexiaMode && L.Current == UiLanguage.German;

    public bool ChecksSpelling() => UsesDyslexiaMode() && SpellingHelp;

    public bool ReadsEasily() => UsesDyslexiaMode() && EasyReading;

    public bool ShowTimestamps { get; set; } = true;

    /// <summary>Alle Namen durch Decknamen ersetzen, auch den eigenen, etwa für Screenshots.</summary>
    public bool HideNames { get; set; }

    /// <summary>Die Heimatwelt hinter Spielernamen zeigen.</summary>
    public bool ShowWorldNames { get; set; } = true;

    /// <summary>Nach dem Senden im Eingabefeld bleiben, statt es zu verlassen.</summary>
    public bool KeepInputFocus { get; set; }

    /// <summary>Werbung für Gil und Carries nicht anzeigen.</summary>
    public bool HideGilAdverts { get; set; } = true;

    /// <summary>Zum Schreiben das große, verschiebbare Fenster öffnen.</summary>
    public bool UseWritingWindow { get; set; } = true;

    /// <summary>Den Chat zusätzlich in Textdateien schreiben.</summary>
    public bool SaveHistory { get; set; }

    /// <summary>Nachrichten hervorheben, in denen der eigene Name fällt.</summary>
    public bool HighlightMentions { get; set; } = true;

    /// <summary>Weitere Namen, auf die geachtet wird, mit Komma getrennt.</summary>
    public string MentionWords { get; set; } = string.Empty;

    /// <summary>Ton bei Ansprache und Flüstern: 1 bis 16 wie &lt;se.1&gt;, 0 = keiner.</summary>
    public int NotificationSound { get; set; }

    /// <summary>Geflüstertes nicht im Chat zeigen, sondern je Person in einem eigenen Fenster.</summary>
    public bool Messenger { get; set; }

    /// <summary>Im Kampf und in Inhalten klappt kein Fenster des Messengers von selbst auf.</summary>
    public bool MessengerWaitsInCombat { get; set; } = true;

    /// <summary>Maximale Anzahl Nachrichten, die im Speicher gehalten werden.</summary>
    public int MaxChatMessages { get; set; } = 500;

    /// <summary>Selbst gewählte Chatfarben; was fehlt, nutzt die Vorgabe.</summary>
    public Dictionary<ChatColor, Vector4> Colors { get; set; } = [];

    /// <summary>Verschieben und Größenänderung des Chatfensters sperren.</summary>
    public bool LockWindow { get; set; }

    /// <summary>Den Neulings-Knopf des Spiels zeigen, sofern der Charakter ihn dort auch hat.</summary>
    public bool ShowNoviceButton { get; set; } = true;

    /// <summary>Alle Fenster außer den Einstellungen eckig und mit kleineren Abständen.</summary>
    public bool CompactLook { get; set; }

    /// <summary>Dieselben Fenster sehen aus wie im Spiel; hat Vorrang vor <see cref="CompactLook"/>.</summary>
    public bool GameLook { get; set; }

    /// <summary>Der gewählte Stil. Eine Methode, damit sie nicht mitgespeichert wird.</summary>
    public Windows.Look ChatLook() =>
        GameLook ? Windows.Look.Game : CompactLook ? Windows.Look.Compact : Windows.Look.Standard;

    /// <summary>Bis 0.5.19.1 die einzige Wahl: Noto Sans oder die Schrift aus Dalamud.</summary>
    public bool SharpFont { get; set; } = true;

    /// <summary>Die gewählte Schrift; ohne eigene Wahl gilt <see cref="SharpFont"/>.</summary>
    public ChatFont? Font { get; set; }

    /// <summary>
    /// Womit der Chat geschrieben ist; eine Schrift, die es nicht mehr gibt, zählt nicht. Eine
    /// Methode, damit sie nicht mitgespeichert wird.
    /// </summary>
    public ChatFont ChosenFont() =>
        Font is { } font && Enum.IsDefined(font) ? font : SharpFont ? ChatFont.NotoSans : ChatFont.Dalamud;

    /// <summary>Deckkraft des Fensterhintergrunds, 0 bis 1.</summary>
    public float WindowOpacity { get; set; } = 0.9f;

    /// <summary>
    /// Spiel-Look: Deckkraft des dunklen Hintergrunds, 0 bis 1; bei 1 ganz schwarz. Ohne eigenen
    /// Wert gilt <see cref="GameBackgroundOpacity"/>.
    /// </summary>
    public float? GameOpacity { get; set; }

    /// <summary>
    /// Wie dunkel der Hintergrund im Spiel-Look ist. Ohne eigenen Wert aus <see cref="WindowOpacity"/>
    /// abgeleitet: Das Spiel dunkelt hinter dem Chat nur etwa um die Hälfte ab, so sieht die übliche
    /// Einstellung von 90 % aus wie dort.
    /// </summary>
    public float GameBackgroundOpacity() => Math.Clamp(GameOpacity ?? WindowOpacity * 0.6f, 0f, 1f);

    /// <summary>Ohne Schreibfenster: lange Nachrichten über der Eingabe umbrochen zeigen.</summary>
    public bool ShowInputPreview { get; set; } = true;

    /// <summary>Beim Tippen eines Befehls passende vorschlagen und erklären.</summary>
    public bool ShowCommandHelp { get; set; } = true;

    /// <summary>Diese RP-Zeichen im Verlauf nicht anzeigen, nur ihre Farbe.</summary>
    public HashSet<RpMark> HiddenMarkers { get; set; } = [];

    /// <summary>Bis Version 2 der Schalter für alle Zeichen zusammen; nur noch zum Übernehmen.</summary>
    public bool HideRpMarkers { get; set; }

    /// <summary>Woran Leser ohne Plugin erkennen, dass von einer langen Nachricht noch ein Teil kommt.</summary>
    public ContinuationMark ContinuationMark { get; set; }

    /// <summary>Pause zwischen den Teilen einer langen Nachricht, siehe <see cref="PartPacing"/>.</summary>
    public float PartPauseSeconds { get; set; } = PartPacing.Default;

    /// <summary>In Sagen, Rufen, Schreien und Emotes nur zeigen, was in der Nähe gesagt wird.</summary>
    public bool LimitChatRange { get; set; }

    /// <summary>Die Reichweite in Yalm, siehe <see cref="ChatRange"/>.</summary>
    public int ChatRangeYalms { get; set; } = ChatRange.Default;

    /// <summary>Die Reichweite als Kreis um den eigenen Charakter zeigen, solange sie gilt.</summary>
    public bool ShowRangeCircle { get; set; }

    /// <summary>Der Snooper über dem Chat ist eingeblendet.</summary>
    public bool SnooperOpen { get; set; }

    /// <summary>Höhe des Snoopers in Pixeln bei Skalierung 1; 0 = Vorgabe.</summary>
    public float SnooperHeight { get; set; }

    // Leer initialisiert: Der JSON-Leser ergänzt vorhandene Listen, statt sie zu ersetzen.
    public List<ChatTab> Tabs { get; set; } = [];

    /// <summary>Die Einstellungen, wenn es noch keine gespeicherten gibt: Dann wird zuerst eingerichtet.</summary>
    public static Configuration ForFirstStart() => new() { SetupPending = true };

    /// <summary>Legt die Standard-Tabs an, wenn noch keine vorhanden sind.</summary>
    public void EnsureTabs()
    {
        if (Tabs.Count == 0)
            Tabs.AddRange(ChatTab.Defaults());

        if (Version < 2)
        {
            MigrateTabNames();
            Version = 2;
        }

        if (Version < 3)
        {
            SplitOldChoices();
            Version = 3;
        }

        if (Version < 4)
        {
            SplitGameMessages();
            Version = 4;
        }

        if (Version < 5)
        {
            // Würfeln gehört zum Rollenspiel. Wer den Tab umbenannt hat, hat ihn selbst eingerichtet.
            foreach (var tab in Tabs.Where(tab => tab.Preset == TabPreset.Roleplay))
                tab.Channels.Add(ChatChannelKind.Dice);

            Version = 5;
        }

        if (Version < 6)
        {
            SplitOtherMessages();
            Version = 6;
        }

        Version = Math.Max(Version, 7);
    }

    /// <summary>
    /// In 0.5.30.0 (Version 6) brachte der Legasthenie-Modus OpenDyslexic von selbst mit. Wer ihn da
    /// schon eingeschaltet hatte, behält sie bei allen Charakteren. Nur beim Start und vor
    /// <see cref="EnsureTabs"/> aufrufen, sonst träfe es auch, wer ihn erst später einschaltet.
    /// </summary>
    public void KeepFontOfDyslexiaMode()
    {
        if (Version != 6 || !DyslexiaMode || !EasyReading)
            return;

        Font = ChatFont.OpenDyslexic;
        foreach (var character in Characters)
            character.Settings[nameof(Font)] = (int)ChatFont.OpenDyslexic;
    }

    // Bis Version 5 standen Gehilfen, Gruppensuche und Co. zusammen unter "Übriges", Wecker und
    // Neulings-Chat unter "System". Was zu sehen war, bleibt es.
    private void SplitOtherMessages()
    {
        foreach (var channels in Tabs.Select(tab => tab.Channels))
        {
            if (channels.Contains(ChatChannelKind.System))
                channels.UnionWith([ChatChannelKind.Alarm, ChatChannelKind.NoviceNotice]);

            if (channels.Contains(ChatChannelKind.Other))
            {
                channels.UnionWith(
                [
                    ChatChannelKind.Retainer, ChatChannelKind.PartyFinder, ChatChannelKind.Signs,
                    ChatChannelKind.Orchestrion, ChatChannelKind.MessageBook, ChatChannelKind.Glamour,
                ]);
            }
        }
    }

    // Version 3 fasste "System, Fehler, FC-Anmeldungen" und "Beute, Handwerk, NPCs" noch zusammen.
    private void SplitGameMessages()
    {
        foreach (var channels in Tabs.Select(tab => tab.Channels))
        {
            if (channels.Contains(ChatChannelKind.System))
                channels.UnionWith([ChatChannelKind.Error, ChatChannelKind.CompanyNotice]);

            if (channels.Contains(ChatChannelKind.Other))
            {
                channels.UnionWith(
                [
                    ChatChannelKind.Loot, ChatChannelKind.Experience, ChatChannelKind.Crafting,
                    ChatChannelKind.Npc, ChatChannelKind.Dice,
                ]);
            }
        }
    }

    // Bis Version 2 gab es "System, Kampflog und Übriges" und die RP-Zeichen je nur zusammen.
    // Was eingeschaltet war, bleibt es auch einzeln.
    private void SplitOldChoices()
    {
        foreach (var tab in Tabs.Where(tab => tab.Channels.Contains(ChatChannelKind.System)))
            tab.Channels.UnionWith([ChatChannelKind.Battle, ChatChannelKind.Other]);

        if (HideRpMarkers)
            HiddenMarkers.UnionWith(HighlightSegmenter.AllMarks);

        HideRpMarkers = false;
    }

    // Bis Version 1 waren die Standardnamen fest deutsch gespeichert. Unveränderte
    // Namen sollen jetzt mit der Sprache wechseln, eigene bleiben.
    private void MigrateTabNames()
    {
        foreach (var tab in Tabs.Where(tab => tab.Preset == TabPreset.None))
        {
            tab.Preset = tab.Name switch
            {
                "Alle" => TabPreset.All,
                "RP" => TabPreset.Roleplay,
                "Gruppe" => TabPreset.Group,
                "Flüstern" => TabPreset.Tell,
                "Community" => TabPreset.Community,
                "System" => TabPreset.System,
                "Neuer Tab" => TabPreset.New,
                _ => TabPreset.None,
            };
        }
    }
}
