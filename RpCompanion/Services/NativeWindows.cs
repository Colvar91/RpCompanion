using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>Wo gerade Fenster des Spiels liegen, die über dem Chat stehen sollen.</summary>
public interface IGameWindows
{
    /// <summary>Flächen in Bildschirmpixeln, links oben ist (0, 0).</summary>
    IReadOnlyList<Area> Covering { get; }
}

/// <summary>Ein sichtbares Element des Spiels, wie die Messhilfe es zeigt.</summary>
/// <param name="Counts">Ob es über dem Chat liegt.</param>
/// <param name="Reason">Warum nicht, sonst leer.</param>
public sealed record GameWindow(string Name, int Layer, Area Area, bool Counts, string Reason);

/// <summary>
/// Liest im Framework-Thread, welche Fenster des Spiels sichtbar sind, und merkt sich,
/// welche Fläche sie wirklich bedecken.
/// <para>
/// Es zählen Fenster mit Rahmen (Inventar, Karte, Dialoge, Tooltips) und eine Handvoll
/// schwebender Elemente wie Menüs und das gezogene Symbol. Leisten, Anzeigen und
/// eingeblendete Texte bleiben unter dem Chat: Ihre Flächen sind groß, aber fast
/// durchsichtig, ein Ausschnitt dort sähe aus wie ein Loch.
/// </para>
/// </summary>
public sealed unsafe class NativeWindows : IGameWindows, IDisposable
{
    // Weniger breit oder hoch sind Marker und Reste, keine Fenster.
    private const float SmallestSide = 12;

    // Was fast den ganzen Bildschirm füllt, ist Überblendung oder Abdunkelung.
    private const float ScreenShare = 0.9f;

    // So weit darf etwas aus dem Rahmen ragen und gehört noch dazu (Reiter, Anzeigen darunter).
    // Was weiter weg liegt, ist ein Rest an anderer Stelle und kein Teil des Fensters.
    private const float Reach = 150;

    // Schwebende Elemente ohne Rahmen, die über dem Chat liegen sollen.
    private static readonly HashSet<string> Floating =
        ["Tooltip", "ContextMenu", "ContextIconMenu", "AddonContextSub", "DragDropS"];

    private readonly IFramework framework;

    // Namen ändern sich nicht; sie jedes Bild neu zu lesen, kostet nur Speicher.
    private readonly Dictionary<nint, (ushort Id, string Name)> names = [];

    // Alle Teile eines Fensters abzugehen ist teuer; das Ergebnis gilt, solange das Fenster
    // gleich liegt, und wird zur Sicherheit regelmäßig erneuert.
    private const int RefreshFrames = 15;
    private readonly Dictionary<nint, (CoverKey Key, Area Area, int Frame)> covers = [];
    private int frame;

    private IReadOnlyList<Area> covering = [];
    private IReadOnlyList<GameWindow> all = [];

    public NativeWindows(IFramework framework)
    {
        this.framework = framework;
        framework.Update += OnFrameworkUpdate;
    }

    public IReadOnlyList<Area> Covering => covering;

    /// <summary>Alle sichtbaren Elemente samt Urteil; nur gefüllt, solange die Messhilfe an ist.</summary>
    public IReadOnlyList<GameWindow> Everything => all;

    public bool Diagnose { get; set; }

    public void Dispose() => framework.Update -= OnFrameworkUpdate;

    private void OnFrameworkUpdate(IFramework _)
    {
        var manager = RaptureAtkUnitManager.Instance();
        if (manager == null)
            return;

        var screen = new Area(0, 0, manager->LastScreenSize.Width, manager->LastScreenSize.Height);
        frame++;
        var found = new List<Area>();
        var list = Diagnose ? new List<GameWindow>() : null;
        var units = &manager->AllLoadedUnitsList;

        for (var i = 0; i < units->Count; i++)
        {
            var unit = units->Entries[i].Value;
            if (unit == null || !unit->IsVisible)
                continue;

            var name = NameOf(unit);
            var shown = default(Area);
            var reason = Judge(unit, name);

            if (reason.Length == 0)
            {
                shown = CachedCover(unit, screen);
                reason = shown.IsEmpty ? "zeichnet nichts" : Size(shown, screen);
            }

            if (reason.Length == 0)
                found.Add(shown);

            list?.Add(new GameWindow(name, (int)unit->DepthLayer, shown, reason.Length == 0, reason));
        }

        covering = found;
        all = list ?? [];

        if (names.Count > 2000)
            names.Clear();

        // Geschlossene Fenster nicht ewig mitschleppen.
        if (frame % 600 == 0)
        {
            foreach (var stale in covers.Where(pair => frame - pair.Value.Frame > 600).Select(pair => pair.Key).ToList())
                covers.Remove(stale);
        }
    }

    private Area CachedCover(AtkUnitBase* unit, Area screen)
    {
        var window = unit->WindowNode == null ? default : RectOf(&unit->WindowNode->AtkResNode);
        var key = new CoverKey(unit->Id, unit->X, unit->Y, unit->GetScaledWidth(true), unit->GetScaledHeight(true), window);

        if (covers.TryGetValue((nint)unit, out var cached) && cached.Key == key && frame - cached.Frame < RefreshFrames)
            return cached.Area;

        var area = Covered(unit, screen);
        covers[(nint)unit] = (key, area, frame);
        return area;
    }

    /// <summary>Woran man erkennt, dass ein Fenster noch genauso daliegt.</summary>
    private readonly record struct CoverKey(ushort Id, short X, short Y, float Width, float Height, Area Frame);

    private string NameOf(AtkUnitBase* unit)
    {
        if (names.TryGetValue((nint)unit, out var known) && known.Id == unit->Id)
            return known.Name;

        var name = unit->NameString;
        names[(nint)unit] = (unit->Id, name);
        return name;
    }

    private static string Judge(AtkUnitBase* unit, string name)
    {
        if (name.StartsWith("ChatLog", StringComparison.Ordinal))
            return "der Chat";

        if (unit->WindowNode == null && !Floating.Contains(name))
            return "Leiste oder Anzeige";

        return unit->Alpha == 0 ? "durchsichtig" : string.Empty;
    }

    private static string Size(Area area, Area screen)
    {
        var width = area.Right - area.Left;
        var height = area.Bottom - area.Top;

        if (width < SmallestSide || height < SmallestSide)
            return "zu klein";

        if (screen.Right > 0 && width >= screen.Right * ScreenShare && height >= screen.Bottom * ScreenShare)
            return "füllt den Bildschirm";

        return string.Empty;
    }

    /// <summary>
    /// Was das Element wirklich zeichnet. Bei Fenstern der Rahmen samt dem, was dicht
    /// daneben herausragt; die angegebene Fläche des Spiels ist oft größer (Schatten) oder
    /// liegt ganz woanders (das gezogene Symbol hängt an der Maus, nicht bei 0, 0).
    /// </summary>
    private static Area Covered(AtkUnitBase* unit, Area screen)
    {
        var frame = unit->WindowNode == null ? null : &unit->WindowNode->AtkResNode;
        var bounds = new Bounds();

        if (frame != null)
        {
            var rect = RectOf(frame);
            bounds.Add(rect);
            bounds.Frame = rect;
            bounds.Limit = new Area(rect.Left - Reach, rect.Top - Reach, rect.Right + Reach, rect.Bottom + Reach);
        }

        Include(&unit->UldManager, ref bounds, 0, frame, screen);
        return bounds.Result;
    }

    private static void Include(AtkUldManager* manager, ref Bounds bounds, int depth, AtkResNode* frame, Area screen)
    {
        if (manager->NodeList == null)
            return;

        for (var i = 0; i < manager->NodeListCount; i++)
        {
            var node = manager->NodeList[i];

            // Der Rahmen samt seinem Schatten ist schon berücksichtigt.
            if (node == null || node == frame || !IsShown(node))
                continue;

            if ((int)node->Type >= 1000)
            {
                var component = ((AtkComponentNode*)node)->Component;
                if (component != null && depth < 3)
                    Include(&component->UldManager, ref bounds, depth + 1, frame, screen);

                continue;
            }

            // Nur, was Pixel zeichnet.
            if (node->Type is not (NodeType.Image or NodeType.Text or NodeType.NineGrid or NodeType.Counter))
                continue;

            var rect = RectOf(node);
            if (rect.Right - rect.Left < 2 || rect.Bottom - rect.Top < 2)
                continue;

            // Den Bildschirm füllende Flächen sind Abdunkelungen, kein Teil des Fensters.
            if (Size(rect, screen) == "füllt den Bildschirm")
                continue;

            if (bounds.Frame is { } around)
            {
                // Was den ganzen Rahmen umschließt, ist Schatten oder Schein dahinter.
                if (rect.Left <= around.Left + 2 && rect.Top <= around.Top + 2
                    && rect.Right >= around.Right - 2 && rect.Bottom >= around.Bottom - 2)
                {
                    continue;
                }

                if (bounds.Limit is { } limit && rect.Intersect(limit) != rect)
                    continue;
            }

            bounds.Add(rect);
        }
    }

    private static Area RectOf(AtkResNode* node) => new(
        node->ScreenX,
        node->ScreenY,
        node->ScreenX + node->GetWidth() * node->ScaleX,
        node->ScreenY + node->GetHeight() * node->ScaleY);

    /// <summary>Der Knoten und alles über ihm ist eingeblendet und nicht durchsichtig.</summary>
    private static bool IsShown(AtkResNode* node)
    {
        for (var current = node; current != null; current = current->ParentNode)
        {
            if (!current->IsVisible() || current->Color.A == 0)
                return false;
        }

        return true;
    }

    /// <summary>Wächst mit jedem gezeichneten Teil.</summary>
    private struct Bounds
    {
        private bool any;
        private Area result;

        public Area? Frame;
        public Area? Limit;

        public readonly Area Result => any ? result : default;

        public void Add(Area rect)
        {
            result = any
                ? new Area(
                    Math.Min(result.Left, rect.Left), Math.Min(result.Top, rect.Top),
                    Math.Max(result.Right, rect.Right), Math.Max(result.Bottom, rect.Bottom))
                : rect;
            any = true;
        }
    }
}
