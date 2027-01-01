namespace RpCompanion.Models;

/// <summary>
/// Was die Ersteinrichtung an den Tabs ändert: welche der mitgelieferten es gibt und wie groß
/// ihre Schrift ist.
/// </summary>
public sealed class StarterTabs(Configuration configuration)
{
    /// <summary>Alle mitgelieferten, in der Reihenfolge, in der sie im Chat stehen.</summary>
    public static readonly IReadOnlyList<TabPreset> Choices = [.. ChatTab.Defaults().Select(tab => tab.Preset)];

    // Abgewählte Tabs: Ein zweiter Klick holt sie zurück, samt allem, was daran eingestellt war.
    private readonly List<ChatTab> removed = [];

    // Zu wessen Liste sie gehören; jeder Charakter hat seine eigene.
    private List<ChatTab> owner = configuration.Tabs;

    /// <summary>Die Schriftgröße der Tabs, 0 = Standard. Gesetzt gilt sie für alle.</summary>
    public int FontSize
    {
        get => configuration.Tabs.Count > 0 ? configuration.Tabs[0].FontSize : 0;
        set => configuration.Tabs.ForEach(tab => tab.FontSize = value);
    }

    public bool Has(TabPreset preset) => configuration.Tabs.Exists(tab => tab.Preset == preset);

    /// <summary>Nimmt den Tab aus dem Chat oder holt ihn zurück. Der letzte bleibt immer.</summary>
    /// <returns>Ob sich etwas geändert hat.</returns>
    public bool Toggle(TabPreset preset)
    {
        if (!ReferenceEquals(owner, configuration.Tabs))
        {
            owner = configuration.Tabs;
            removed.Clear();
        }

        if (!Has(preset))
        {
            Restore(preset);
            return true;
        }

        // Was der Messenger aus dem Chat nimmt, zählt nicht: Es bliebe kein Tab zu sehen.
        var rest = configuration.Tabs.FindAll(tab => tab.Preset != preset);
        if (rest.TrueForAll(tab => configuration.Messenger && tab.ShowsOnlyTells()))
            return false;

        removed.AddRange(configuration.Tabs.Where(tab => tab.Preset == preset));
        configuration.Tabs.RemoveAll(tab => tab.Preset == preset);
        return true;
    }

    private void Restore(TabPreset preset)
    {
        var tabs = removed.FindAll(tab => tab.Preset == preset);
        removed.RemoveAll(tab => tab.Preset == preset);
        if (tabs.Count == 0)
            tabs.Add(ChatTab.Defaults().First(tab => tab.Preset == preset));

        // Die Größe kann inzwischen eine andere sein.
        var size = FontSize;
        tabs.ForEach(tab => tab.FontSize = size);

        // Vor den ersten, der in der üblichen Reihenfolge danach kommt.
        var next = configuration.Tabs.FindIndex(tab => tab.Preset > preset);
        configuration.Tabs.InsertRange(next < 0 ? configuration.Tabs.Count : next, tabs);
    }
}
