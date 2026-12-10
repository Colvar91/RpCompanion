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

    /// <summary>Sprache der Oberfläche.</summary>
    public UiLanguage Language { get; set; } = UiLanguage.Auto;

    public bool OpenChatWindowOnStart { get; set; } = true;

    public bool ShowTimestamps { get; set; } = true;

    /// <summary>Namen anderer durch Decknamen ersetzen, etwa für Screenshots.</summary>
    public bool HideNames { get; set; }

    /// <summary>Die Heimatwelt hinter Spielernamen zeigen.</summary>
    public bool ShowWorldNames { get; set; } = true;

    /// <summary>Den Chat des Spiels ausblenden, solange unser Fenster offen ist.</summary>
    public bool ReplaceNativeChat { get; set; } = true;

    /// <summary>Fenster des Spiels (Inventar, Karte ...) liegen über dem Chat, nicht darunter.</summary>
    public bool GameWindowsAboveChat { get; set; } = true;

    /// <summary>Gleiche Meldungen hintereinander als eine Zeile mit Zähler zeigen.</summary>
    public bool CollapseDuplicates { get; set; } = true;

    /// <summary>Nach dem Senden im Eingabefeld bleiben, statt es zu verlassen.</summary>
    public bool KeepInputFocus { get; set; }

    /// <summary>Werbung von Gil-Händlern nicht anzeigen.</summary>
    public bool HideGilAdverts { get; set; } = true;

    /// <summary>Das "end", mit dem LMeter und Co. Kämpfe in ACT beenden, nicht anzeigen.</summary>
    public bool HideActEnd { get; set; } = true;

    /// <summary>Zum Schreiben das große, verschiebbare Fenster öffnen.</summary>
    public bool UseWritingWindow { get; set; } = true;

    /// <summary>Den Verlauf nach Neustart, Absturz und Relog zurückholen.</summary>
    public bool RestoreHistory { get; set; } = true;

    /// <summary>Den Chat zusätzlich in Textdateien schreiben.</summary>
    public bool SaveHistory { get; set; }

    /// <summary>Nachrichten hervorheben, in denen der eigene Name fällt.</summary>
    public bool HighlightMentions { get; set; } = true;

    /// <summary>Weitere Namen, auf die geachtet wird, mit Komma getrennt.</summary>
    public string MentionWords { get; set; } = string.Empty;

    /// <summary>Ton bei Ansprache und Flüstern: 1 bis 16 wie &lt;se.1&gt;, 0 = keiner.</summary>
    public int NotificationSound { get; set; }

    /// <summary>Maximale Anzahl Nachrichten, die im Speicher gehalten werden.</summary>
    public int MaxChatMessages { get; set; } = 500;

    /// <summary>Selbst gewählte Chatfarben; was fehlt, nutzt die Vorgabe.</summary>
    public Dictionary<ChatColor, Vector4> Colors { get; set; } = [];

    /// <summary>Fenster nicht aus dem sichtbaren Bereich schieben lassen.</summary>
    public bool ClampToScreen { get; set; } = true;

    /// <summary>Das Chatfenster während Zwischensequenzen ausblenden.</summary>
    public bool HideInCutscenes { get; set; } = true;

    /// <summary>Verschieben und Größenänderung des Chatfensters sperren.</summary>
    public bool LockWindow { get; set; }

    /// <summary>Deckkraft des Fensterhintergrunds, 0 bis 1.</summary>
    public float WindowOpacity { get; set; } = 0.9f;

    // Leer initialisiert: Der JSON-Leser ergänzt vorhandene Listen, statt sie zu ersetzen.
    public List<ChatTab> Tabs { get; set; } = [];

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
