using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Config;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using RpCompanion.Models;

namespace RpCompanion.Services;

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
        var (width, height) = ((float)node->GetWidth(), (float)node->GetHeight());

        // Ist die Oberfläche vergrößert, steht das nicht am Rahmen, sondern an den Knoten darüber.
        for (var current = node; current != null; current = current->ParentNode)
        {
            width *= current->ScaleX;
            height *= current->ScaleY;
        }

        var tooltip = new Area(node->ScreenX, node->ScreenY, node->ScreenX + width, node->ScreenY + height);

        var size = RaptureAtkUnitManager.Instance()->LastScreenSize;
        var screen = new Area(0, 0, size.Width, size.Height);

        if (TooltipPlacement.Place(tooltip, windows, cursor, screen) is not { } placed)
            return;

        unit->SetPosition(
            (short)(unit->X + placed.Left - tooltip.Left),
            (short)(unit->Y + placed.Top - tooltip.Top));
    }
}
