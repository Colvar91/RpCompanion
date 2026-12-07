using Dalamud.Configuration;
using RpCompanion.Models;

namespace RpCompanion;

/// <summary>
/// Plugin-Einstellungen. Dalamud serialisiert sie als JSON nach
/// %APPDATA%\XIVLauncher\pluginConfigs\RpCompanion.json.
/// Charakterprofile gehören nicht hier hinein, sie bekommen eigene Dateien.
/// </summary>
[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public bool OpenChatWindowOnStart { get; set; } = true;

    public bool ShowTimestamps { get; set; } = true;

    /// <summary>Den Chat des Spiels ausblenden, solange unser Fenster offen ist.</summary>
    public bool ReplaceNativeChat { get; set; } = true;

    /// <summary>Maximale Anzahl Nachrichten, die im Speicher gehalten werden.</summary>
    public int MaxChatMessages { get; set; } = 500;

    /// <summary>Im Chat den Namen aus dem RP-Profil statt des Spielnamens zeigen.</summary>
    public bool ShowRpNames { get; set; } = true;

    /// <summary>Karte beim Anvisieren von Spielern mit Profil oder Notiz zeigen.</summary>
    public bool ShowTargetCard { get; set; } = true;

    /// <summary>Bewegung im Banner der Einstellungen.</summary>
    public bool AnimateBanner { get; set; } = true;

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
    }
}
