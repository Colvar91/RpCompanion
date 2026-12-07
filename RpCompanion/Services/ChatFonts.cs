using Dalamud.Interface.ManagedFontAtlas;
using RpCompanion.Localization;

namespace RpCompanion.Services;

/// <summary>
/// Stellt die Dalamud-Schrift in den wählbaren Größen bereit. Eigene Schriften
/// statt Hochskalieren, damit der Text scharf bleibt.
/// </summary>
public sealed class ChatFonts(IFontAtlas atlas) : IDisposable
{
    /// <summary>Wählbare Größen in Pixeln; 0 steht für die Standardschrift.</summary>
    public static readonly IReadOnlyList<int> Sizes = [0, 12, 14, 16, 18, 20, 22, 24, 28, 32];

    // Erst bei Bedarf gebaut und dann behalten.
    private readonly Dictionary<int, IFontHandle> handles = [];

    public static string Label(int size) => size == 0 ? L.DefaultSize : $"{size} px";

    /// <summary>
    /// Aktiviert die Größe bis zum Dispose des Rückgabewerts. Liefert null für die
    /// Standardschrift; solange eine Größe noch gebaut wird, bleibt die bisherige aktiv.
    /// </summary>
    public IDisposable? Push(int size)
    {
        if (size == 0 || !Sizes.Contains(size))
            return null;

        if (!handles.TryGetValue(size, out var handle))
        {
            handle = atlas.NewDelegateFontHandle(
                build => build.OnPreBuild(toolkit => toolkit.AddDalamudDefaultFont(size)));
            handles[size] = handle;
        }

        return handle.Push();
    }

    public void Dispose()
    {
        foreach (var handle in handles.Values)
            handle.Dispose();

        handles.Clear();
    }
}
