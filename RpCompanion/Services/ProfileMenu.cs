using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;

namespace RpCompanion.Services;

/// <summary>Setzt "RP-Profil" ins Menü, das das Spiel nach einem Rechtsklick auf Spieler zeigt.</summary>
/// <param name="show">Öffnet das Profil zu Name und Heimatwelt.</param>
public sealed class ProfileMenu : IDisposable
{
    private readonly IContextMenu menu;
    private readonly IPluginLog log;
    private readonly Func<bool> enabled;
    private readonly Action<string, string?> show;

    public ProfileMenu(IContextMenu menu, IPluginLog log, Func<bool> enabled, Action<string, string?> show)
    {
        this.menu = menu;
        this.log = log;
        this.enabled = enabled;
        this.show = show;
        menu.OnMenuOpened += OnMenuOpened;
    }

    public void Dispose() => menu.OnMenuOpened -= OnMenuOpened;

    private void OnMenuOpened(IMenuOpenedArgs args)
    {
        try
        {
            if (!enabled() || args.MenuType != ContextMenuType.Default || args.Target is not MenuTargetDefault target)
                return;

            // Gegenstände, NPCs und Gehilfen haben keine öffentliche Heimatwelt.
            var name = target.TargetName;
            if (string.IsNullOrEmpty(name) || target.TargetHomeWorld.ValueNullable is not { IsPublic: true } world)
                return;

            var worldName = world.Name.ExtractText();
            args.AddMenuItem(new MenuItem
            {
                Name = L.RpProfile,
                PrefixChar = 'R',
                OnClicked = _ => show(name, worldName),
            });
        }
        catch (Exception ex)
        {
            // Etwa nach einem Spielupdate: Das Menü des Spiels soll trotzdem aufgehen.
            log.Warning(ex, "\"RP-Profil\" fehlt im Menü des Spiels.");
        }
    }
}
