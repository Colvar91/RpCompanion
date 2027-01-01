using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Der scrollbare Verlauf im Chat und in den Flüsterfenstern: folgt dem Ende, bleibt beim
/// Zurückblättern stehen und zeichnet nur, was zu sehen ist. Jedes Fenster braucht seine
/// eigene Instanz, wo man gerade steht, merkt sich ein <see cref="HistoryState"/>.
/// </summary>
public sealed class HistoryPane(
    Configuration configuration, ChatFonts fonts, ItemTooltip itemTooltip, MessageClicks clicks, NameMask mask,
    HistorySelection selection, ReadMentions readMentions)
{
    // So viele unsichtbare Nachrichten werden je Bild höchstens neu gemessen. Sonst misst
    // etwa beim Ziehen am Fensterrand jedes Bild den ganzen Verlauf (bei 1000 rund 30 ms).
    private const int MeasuresPerFrame = 100;

    private readonly LineHeights lineHeights = new();

    // Spiel-Look: die Bildlaufleiste links.
    private readonly GameChrome.Scrollbar scrollbar = new();

    // Die neueste Nummer zur zuletzt gesehenen Liste; sie ändert sich nur mit einer neuen Liste.
    private (IReadOnlyList<ChatEntry>? Entries, long Id) latest;

    // Ob man im vorigen Bild schon schrieb und ob man sich in diesem dem Chat zuwendet.
    private bool wasWriting;
    private bool attended;

    /// <summary>Öffnet das Flüstergespräch mit einer angeklickten Person.</summary>
    public Action<PlayerLink> Whisper { get; set; } = _ => { };

    /// <summary>
    /// Steht in einem Fenster des Messengers. Im Spiel-Look liegt der Verlauf dort wie die Listen
    /// des Spiels in einer dunklen Fläche, mit der Bildlaufleiste rechts.
    /// </summary>
    public bool InWhisperWindow { get; init; }

    /// <summary>
    /// Im Messenger der kurze Name vor einer Nachricht. Null im Chat, dort steht der volle, und
    /// wenn niemand spricht, etwa bei einer Fehlermeldung des Spiels.
    /// </summary>
    public Func<ChatEntry, string?>? Speaker { get; set; }

    /// <summary>Wird im Verlauf gezeichnet, etwa ein Griff, der sonst die Maus nicht bekäme.</summary>
    public Action? Overlay { get; set; }

    /// <summary>Ob man gerade außerhalb dieses Fensters für den Chat schreibt, also im Schreibfenster.</summary>
    public Func<bool> WritesElsewhere { get; set; } = () => false;

    /// <param name="footerHeight">So viel Platz bleibt darunter für die Eingabe.</param>
    public void Draw(
        ChatTab tab,
        HistoryState state,
        Func<ChatEntry, bool> shows,
        IReadOnlyList<ChatEntry> entries,
        float footerHeight)
    {
        attended = Attends();

        // Im Spiel-Look stehen die Nachrichten wie dort so dicht wie die Zeilen in ihnen.
        var scale = ImGuiHelpers.GlobalScale;
        var gameLook = Theme.GameLook;
        var panel = gameLook && InWhisperWindow;
        using var dense = ImRaii.PushStyle(
            ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemSpacing with { Y = panel ? 3 * scale : 0 }, gameLook);

        using (PushMessageGap(tab))
        {
            if (Follows(state))
                StayAtEnd(tab, state, shows, entries);
            else
                KeepPlace(state, shows, entries);
        }

        // Von der Bildlaufleiste des Spiel-Looks gewünscht.
        if (state.ScrollTo is { } target)
        {
            ImGuiP.SetNextWindowScroll(new Vector2(-1, target));
            state.ScrollTo = null;
        }

        // Im Spiel-Look steht links davon die Bildlaufleiste, wie dort, in einem Fenster rechts.
        var gutter = panel ? 13 * scale : gameLook ? GameChrome.Gutter : 0;
        var min = ImGui.GetCursorScreenPos();
        var max = min + ImGui.GetContentRegionAvail() - new Vector2(0, footerHeight);
        if (panel)
            GameChrome.DrawPanel(ImGui.GetWindowDrawList(), min, max);
        else if (gameLook)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + gutter);

        // Eigener Scrollbereich; negative Höhe lässt unten Platz für die Eingabe.
        using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(8, 6) * scale, panel))
        using (var child = ImRaii.Child(
            $"##messages{tab.Id}",
            new Vector2(panel ? -gutter : 0, -footerHeight),
            true,
            !gameLook ? ImGuiWindowFlags.None
                // Ohne Rahmen ließe ImGui sonst den Innenabstand weg.
                : panel ? ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.AlwaysUseWindowPadding
                : ImGuiWindowFlags.NoScrollbar))
        {
            if (child.Success)
            {
                using var gap = PushMessageGap(tab);
                DrawHistory(tab, state, shows, entries);
            }
        }

        if (panel)
        {
            DrawScrollbar(state, max.X - gutter / 2, gutter, 5 * scale);

            // Unter der Fläche gilt wieder der Abstand des Fensters, nicht der zwischen den Zeilen.
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 3 * scale);
        }
        else if (gameLook)
            DrawScrollbar(state, min.X + gutter / 2, gutter, 0);
    }

    /// <summary>
    /// Der im Tab eingestellte Abstand kommt zu dem zwischen den Nachrichten hinzu. Jede Nachricht
    /// ist eine Zeile für sich, deshalb trennt er Beitrag von Beitrag. Nur für den Verlauf und
    /// alles, was seine Höhe ausrechnet: Unter ihm soll die Eingabe nicht weiter rutschen.
    /// </summary>
    private static IDisposable PushMessageGap(ChatTab tab)
    {
        var gap = tab.ValidMessageGap() * ImGuiHelpers.GlobalScale;
        var spacing = ImGui.GetStyle().ItemSpacing;
        return ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, spacing with { Y = spacing.Y + gap }, gap > 0);
    }

    /// <summary>Spiel-Look: die Leiste neben dem Verlauf, eingestellt auf dessen Stand.</summary>
    private void DrawScrollbar(HistoryState state, float x, float width, float inset)
    {
        if (state.View is not { } view)
            return;

        var top = view.Position.Y + inset;
        var bottom = view.Position.Y + view.Height - inset;
        var target = scrollbar.Draw("##scrollbar", x, width, top, bottom, view.Scroll, view.MaxScroll, view.Height);
        if (target is not { } wanted)
            return;

        state.ScrollTo = wanted;
        state.Following = wanted >= view.MaxScroll - 1f;
    }

    private void DrawHistory(ChatTab tab, HistoryState state, Func<ChatEntry, bool> shows, IReadOnlyList<ChatEntry> entries)
    {
        Overlay?.Invoke();

        // Wer hochgescrollt hat, soll dort bleiben, alle anderen folgen dem Ende. Nur
        // eine Bewegung nach oben löst davon: Bricht der Text neu um (Tab zum ersten Mal
        // offen, Fenstergröße geändert), wächst bloß der Verlauf unter einem.
        var scroll = ImGui.GetScrollY();
        if (scroll >= ImGui.GetScrollMaxY() - 1f)
            state.Following = true;
        else if (scroll < state.LastScroll - 1f)
            state.Following = false;

        state.LastScroll = scroll;
        state.ScrollY = Follows(state) ? 0 : scroll;
        state.Drawn = entries;
        state.View = new HistoryView(ImGui.GetWindowPos(), ImGui.GetWindowHeight(), scroll, ImGui.GetScrollMaxY());

        // Die Schriftgröße gilt nur für den Verlauf dieses Tabs.
        using var font = fonts.Push(tab.FontSize);

        ChatLink? hoveredLink = null;
        ChatEntry? hoveredEntry = null;

        var width = ImGui.GetContentRegionAvail().X;
        var shape = new LineShape(
            width,
            ImGui.GetFont(),
            ImGui.GetFontSize(),
            configuration.ShowTimestamps,
            configuration.ShowWorldNames,
            mask.Word,
            tab.RpColors ? MarkerShape() : 0,
            Theme.GameLook);
        state.Shape = shape;

        selection.Begin(state, HashCode.Combine(shape.Worlds, shape.Names, shape.Markers));
        var budget = MeasuresPerFrame;
        foreach (var entry in entries)
        {
            if (!shows(entry) || Hides(entry))
                continue;

            // Noch nicht in dieser Form gemessen (andere Breite, Schrift, Zeitstempel): Bis
            // dahin gilt die alte Höhe, sonst eine Zeile.
            var exact = lineHeights.TryGet(entry, shape, out var height);
            if (!exact)
                height = lineHeights.Previous(entry) ?? ImGui.GetTextLineHeight();

            // Außerhalb des Sichtbaren genügt es, den Platz zu belegen. Ungemessenes kommt
            // nach und nach dran, Sichtbares immer sofort.
            if (!ImGui.IsRectVisible(new Vector2(width, height)) && (exact || budget-- <= 0))
            {
                ImGui.Dummy(new Vector2(width, height));
                continue;
            }

            var top = ImGui.GetCursorScreenPos().Y;
            var hit = DrawLine(entry, tab, selection);
            MarkLine(entry, top);
            lineHeights.Set(entry, shape, ImGui.GetCursorScreenPos().Y - top - ImGui.GetStyle().ItemSpacing.Y);
            if (hit.Hovered || hit.Link is not null)
            {
                hoveredEntry = entry;
                hoveredLink = hit.Link;
            }
        }

        // Beim Markieren verdeckte er nur den Text.
        if (hoveredLink is ItemLink item && !selection.IsHeldIn(state))
            itemTooltip.Draw(item.ItemId, item.IsHq);

        clicks.Handle(hoveredEntry, hoveredLink, Whisper, selection.IsIn(state) ? Selected : null);

        if (Follows(state))
            ImGui.SetScrollHereY(1f);

        if (selection.End(hoveredLink is not null, Selected))
            state.Following = false;

        string Selected() => selection.TextIn(
            entries.Where(entry => shows(entry) && !Hides(entry)),
            entry => ChatMessageRenderer.TextOf(
                entry, configuration.ShowWorldNames, mask, tab.RpColors, Speaker?.Invoke(entry)));
    }

    /// <summary>Solange jemand Text markiert, rückt Neues ihm den nicht unter der Maus weg.</summary>
    private bool Follows(HistoryState state) => state.Following && !selection.IsHeldIn(state);

    /// <param name="selectable">Null beim bloßen Messen.</param>
    private LineHit DrawLine(ChatEntry entry, ChatTab tab, HistorySelection? selectable) => ChatMessageRenderer.Draw(
        entry, configuration.ShowTimestamps, configuration.ShowWorldNames, itemTooltip.ColorOf, mask, tab.RpColors,
        Speaker?.Invoke(entry), selectable);

    private int MarkerShape()
    {
        var shape = 0;
        foreach (var mark in configuration.HiddenMarkers)
            shape |= 1 << (int)mark;

        // Ohne eigene Farbe erkennt das Plugin Rede nur in Emotes und lässt sie sonst stehen.
        return shape != 0 && ChatColors.QuotesEverywhere ? shape | 1 : shape;
    }

    /// <summary>
    /// Kommt etwas Neues, während die Ansicht am Ende steht, wird es vorab gemessen und
    /// gleich ans neue Ende gescrollt. Sonst stünde der Text für ein Bild falsch: Fällt bei
    /// vollem Verlauf oben eine lange Nachricht weg, klaffte unten kurz eine Lücke. Vor dem
    /// Öffnen des Scrollbereichs aufrufen.
    /// </summary>
    private void StayAtEnd(ChatTab tab, HistoryState state, Func<ChatEntry, bool> shows, IReadOnlyList<ChatEntry> entries)
    {
        // Wer gerade am Mausrad dreht, scrollt selbst.
        if (state.Drawn.Count == 0 || ReferenceEquals(state.Drawn, entries) || ImGui.GetIO().MouseWheel != 0)
            return;

        var shown = entries.Where(entry => shows(entry) && !Hides(entry)).ToList();
        var fresh = shown.Where(entry => lineHeights.Previous(entry) is null).Take(MeasuresPerFrame).ToList();
        if (fresh.Count > 0)
        {
            using var font = fonts.Push(tab.FontSize);
            HiddenLayout.Run(state.Shape.Width, () =>
            {
                foreach (var entry in fresh)
                {
                    var top = ImGui.GetCursorScreenPos().Y;
                    DrawLine(entry, tab, selectable: null);
                    lineHeights.Set(
                        entry, state.Shape, ImGui.GetCursorScreenPos().Y - top - ImGui.GetStyle().ItemSpacing.Y);
                }
            });
        }

        // Dieselben Höhen wie gleich beim Zeichnen; ImGui begrenzt den Scrollstand aufs Ende.
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var total = shown.Sum(entry => (lineHeights.Previous(entry) ?? state.Shape.FontSize) + spacing) - spacing;
        if (total <= 0)
            return;

        ImGui.SetNextWindowContentSize(new Vector2(0, total));
        ImGuiP.SetNextWindowScroll(new Vector2(-1, total));
    }

    /// <summary>
    /// Fallen oben alte Nachrichten weg, rückt die Ansicht mit. Vor dem Öffnen des
    /// Scrollbereichs aufrufen, sonst springt der Text für ein Bild.
    /// </summary>
    private void KeepPlace(HistoryState state, Func<ChatEntry, bool> shows, IReadOnlyList<ChatEntry> entries)
    {
        // Am Ende (0) folgt die Ansicht ohnehin den neuen Nachrichten.
        if (state.ScrollY <= 0 || ReferenceEquals(state.Drawn, entries))
            return;

        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var removed = ScrollAnchor.RemovedAbove(
            state.Drawn,
            entries,
            entry => shows(entry) && !Hides(entry) && lineHeights.TryGet(entry, state.Shape, out var height)
                ? height + spacing
                : 0,
            state.ScrollY);

        if (removed > 0)
            ImGuiP.SetNextWindowScroll(new Vector2(-1, Math.Max(0, state.ScrollY - removed)));
    }

    /// <summary>Die Reichweite blendet die Nachricht aus.</summary>
    public bool Hides(ChatEntry entry) =>
        configuration.LimitChatRange && ChatRange.IsBeyond(entry, configuration.ChatRangeYalms);

    /// <summary>Ändert sich, sobald die Reichweite anders entscheidet; 0 ohne Reichweite.</summary>
    public int RangeFilter => configuration.LimitChatRange ? ChatRange.Clamp(configuration.ChatRangeYalms) : 0;

    /// <summary>
    /// Ein Klick irgendwo ins Fenster, oder man fängt an zu schreiben: Dann gelten die Ansprachen,
    /// die gerade zu sehen sind, als gelesen. Wer schon schreibt, übersieht eine neue dagegen leicht.
    /// </summary>
    private bool Attends()
    {
        var writing = ImGui.GetIO().WantTextInput
            && (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) || WritesElsewhere());
        var starts = writing && !wasWriting;
        wasWriting = writing;

        // Ein Textfeld, das noch aktiv ist, hielte den Klick sonst zurück.
        return starts
            || ((ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                && ImGui.IsWindowHovered(
                    ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem));
    }

    /// <summary>
    /// Ein goldener Balken am linken Rand und ein Schimmer, wenn jemand einen anspricht. Ist es
    /// gelesen, bleibt nur der Balken, blass, damit man die Stelle wiederfindet.
    /// </summary>
    private void MarkLine(ChatEntry entry, float top)
    {
        if (!entry.IsMention)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        var (inset, thickness) = Theme.Compact ? (scale, 2 * scale) : (2 * scale, 3 * scale);
        var left = ImGui.GetWindowPos().X + inset;
        var bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y;
        var draw = ImGui.GetWindowDrawList();

        var right = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X;
        var now = Environment.TickCount64;
        if (attended && ImGui.IsRectVisible(new Vector2(left, top), new Vector2(right, bottom)))
            readMentions.Read(entry, now);

        if (!configuration.HighlightMentions)
            return;

        var glow = readMentions.Glow(entry, now);
        draw.AddRectFilled(
            new Vector2(left, top), new Vector2(left + thickness, bottom),
            ImGui.GetColorU32(Theme.Gold with { W = 0.35f + 0.65f * glow }));
        draw.AddRectFilled(
            new Vector2(left, top), new Vector2(right, bottom), ImGui.GetColorU32(Theme.Gold with { W = 0.12f * glow }));
    }

    // Ein weiter oben stehender Block kann den neuesten Teil enthalten.
    public long LatestId(IReadOnlyList<ChatEntry> entries)
    {
        if (!ReferenceEquals(latest.Entries, entries))
            latest = (entries, entries.Count > 0 ? entries.Max(entry => entry.LastId) : 0);

        return latest.Id;
    }
}

/// <summary>Wo man in einem Verlauf steht und was man schon gesehen hat; nicht gespeichert.</summary>
public sealed class HistoryState
{
    /// <summary>Neueste Nachricht, als der Verlauf zuletzt gesehen wurde; setzt das Fenster.</summary>
    public long SeenId { get; set; }

    /// <summary>Die Ansicht bleibt bei der neuesten Nachricht.</summary>
    public bool Following { get; set; } = true;

    /// <summary>Scrollstand im vorigen Bild, um ein Hochscrollen zu bemerken.</summary>
    public float LastScroll { get; set; }

    /// <summary>Scrollstand beim letzten Zeichnen, 0 wenn am Ende.</summary>
    public float ScrollY { get; set; }

    /// <summary>Lage und Scrollstand des Verlaufs in diesem Bild, für die Bildlaufleiste.</summary>
    public HistoryView? View { get; set; }

    /// <summary>Scrollstand, den die Bildlaufleiste fürs nächste Bild verlangt.</summary>
    public float? ScrollTo { get; set; }

    /// <summary>Die damals gezeichneten Nachrichten und womit ihre Höhe gemessen wurde.</summary>
    public IReadOnlyList<ChatEntry> Drawn { get; set; } = [];

    public LineShape Shape { get; set; }

    // Das letzte Ergebnis von CountUnread und wofür es gilt.
    private IReadOnlyList<ChatEntry>? countedEntries;
    private (long SeenId, (int, int) Filter) countedFor;
    private int unread;

    /// <summary>
    /// Zählt Ungelesenes nur neu, wenn sich etwas geändert hat, statt in jedem Bild den
    /// ganzen Verlauf durchzugehen.
    /// </summary>
    /// <param name="filter">Ändert sich, sobald <paramref name="counts"/> anders entscheidet.</param>
    public int CountUnread(IReadOnlyList<ChatEntry> entries, (int, int) filter, Func<ChatEntry, bool> counts)
    {
        if (!ReferenceEquals(countedEntries, entries) || countedFor != (SeenId, filter))
        {
            countedEntries = entries;
            countedFor = (SeenId, filter);
            unread = entries.Count(entry => entry.LastId > SeenId && counts(entry));
        }

        return unread;
    }
}

/// <summary>Wo der Verlauf steht und wie weit er gescrollt ist.</summary>
public readonly record struct HistoryView(Vector2 Position, float Height, float Scroll, float MaxScroll);
