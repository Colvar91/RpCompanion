using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;

namespace RpCompanion.Services;

/// <summary>
/// Strg+C für markierten Text. Dalamud reicht Tasten nur an Fenster weiter, solange in einem davon
/// getippt wird; beim Markieren ist das nie so. Deshalb wird hier beim Spiel nachgesehen, das den
/// Druck dann auch nicht mehr bekommt.
/// </summary>
public sealed class CopyShortcut : IDisposable
{
    private readonly IFramework framework;
    private readonly IKeyState keyState;
    private readonly Func<bool> hasSelectedText;
    private readonly Action copy;

    public CopyShortcut(IFramework framework, IKeyState keyState, Func<bool> hasSelectedText, Action copy)
    {
        this.framework = framework;
        this.keyState = keyState;
        this.hasSelectedText = hasSelectedText;
        this.copy = copy;

        framework.Update += OnFrameworkUpdate;
    }

    public void Dispose() => framework.Update -= OnFrameworkUpdate;

    private void OnFrameworkUpdate(IFramework _)
    {
        // AltGr meldet sich als Strg und Alt zugleich.
        if (!keyState[VirtualKey.C] || !keyState[VirtualKey.CONTROL] || keyState[VirtualKey.MENU] || !hasSelectedText())
            return;

        // Gehalten meldet sich die Taste wieder; noch einmal dasselbe zu kopieren schadet nicht.
        keyState[VirtualKey.C] = false;
        copy();
    }
}
