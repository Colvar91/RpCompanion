using System.Numerics;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Config;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Wo unsere Fenster gerade auf dem Bildschirm liegen, in Koordinaten des Spiels. Die
/// Fenster melden sich beim Zeichnen; was länger nicht gezeichnet wurde, zählt nicht.
/// </summary>
public sealed class ChatScreenAreas
{
    private const long Fresh = 300;

    private readonly Lock sync = new();
    private readonly Dictionary<string, (Area Area, long Tick)> areas = [];
    private Vector2 cursor;

    public void Report(string window, Area area)
    {
        lock (sync)
            areas[window] = (area, Environment.TickCount64);
    }

    public void ReportCursor(Vector2 position)
    {
        lock (sync)
            cursor = position;
    }

    public (IReadOnlyList<Area> Areas, Vector2 Cursor) Current()
    {
        var now = Environment.TickCount64;
        lock (sync)
            return ([.. areas.Values.Where(entry => now - entry.Tick < Fresh).Select(entry => entry.Area)], cursor);
    }
}

/// <summary>
/// Gegenstands- und Aktions-Tooltips des Spiels folgen dem Mauszeiger und gingen sonst
/// über dem Chat auf. Liegen sie darauf, rücken sie daneben. Nur wenn das Spiel sie
/// "neben dem Mauszeiger" zeigt; feste Positionen bleiben, wie man sie eingestellt hat.
/// </summary>
public sealed unsafe class TooltipMover : IDisposable
{
    private static readonly string[] Tooltips = ["ItemDetail", "ActionDetail"];

    private readonly IAddonLifecycle lifecycle;
    private readonly IGameConfig gameConfig;
    private readonly ChatScreenAreas areas;

    public TooltipMover(IAddonLifecycle lifecycle, IGameConfig gameConfig, ChatScreenAreas areas)
    {
        this.lifecycle = lifecycle;
        this.gameConfig = gameConfig;
        this.areas = areas;

        lifecycle.RegisterListener(AddonEvent.PostUpdate, Tooltips, OnUpdate);
    }

    public void Dispose() => lifecycle.UnregisterListener(AddonEvent.PostUpdate, Tooltips, OnUpdate);

    private void OnUpdate(AddonEvent type, AddonArgs args)
    {
        // 0 heißt "neben dem Mauszeiger".
        if (!gameConfig.TryGet(UiControlOption.DetailTrackingType, out uint tracking) || tracking != 0)
            return;

        var unit = (AtkUnitBase*)args.Addon.Address;
        if (unit == null || !unit->IsVisible || unit->WindowNode == null)
            return;

        var (windows, cursor) = areas.Current();
        if (windows.Count == 0)
            return;

        // Sichtbar ist der Rahmen; die Fläche des Addons ist etwas größer.
        var node = &unit->WindowNode->AtkResNode;
        var tooltip = new Area(
            node->ScreenX,
            node->ScreenY,
            node->ScreenX + node->GetWidth() * node->ScaleX,
            node->ScreenY + node->GetHeight() * node->ScaleY);

        var size = RaptureAtkUnitManager.Instance()->LastScreenSize;
        var screen = new Area(0, 0, size.Width, size.Height);

        if (TooltipPlacement.Place(tooltip, windows, cursor, screen) is not { } placed)
            return;

        unit->SetPosition(
            (short)(unit->X + placed.Left - tooltip.Left),
            (short)(unit->Y + placed.Top - tooltip.Top));
    }
}
