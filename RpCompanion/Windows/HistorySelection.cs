using System.Numerics;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Text im Verlauf mit der Maus markieren und kopieren. Wie im Browser gibt es nur eine Markierung
/// auf einmal: Alle Fenster teilen sich dieses Exemplar, und sie gilt, bis man woanders hinklickt.
/// </summary>
public sealed class HistorySelection
{
    // So viel schneller scrollt es, je weiter man über den Rand hinauszieht, in Pixeln je Sekunde.
    private const float ScrollPerPixel = 8;

    private readonly TextSelection selection = new();

    // Der Verlauf, in dem markiert ist, und wie sein Text damals aussah.
    private object? owner;
    private int ownerForm;
    private bool held;
    private bool copyRequested;
    private long lastDrawTick;

    // Der Verlauf, der gerade gezeichnet wird, und darin die Nachricht, die der Maus am nächsten ist.
    private object? view;
    private int viewForm;
    private Vector2 mouse;
    private PlacedText? nearest;

    /// <summary>Gerade ist etwas markiert und zu sehen. Strg+C gehört dann uns und nicht dem Spiel.</summary>
    public bool IsShown => !selection.IsEmpty && Environment.TickCount64 - lastDrawTick < 200;

    /// <summary>Kopiert den markierten Text, sobald er das nächste Mal gezeichnet wird.</summary>
    public void RequestCopy() => copyRequested = true;

    /// <summary>In diesem Verlauf wird gerade markiert; er soll solange nicht von selbst scrollen.</summary>
    public bool IsHeldIn(object history) => held && owner == history;

    /// <summary>In diesem Verlauf ist Text markiert.</summary>
    public bool IsIn(object history) => owner == history && !selection.IsEmpty;

    /// <summary>Im Scrollbereich aufrufen, bevor die Nachrichten gezeichnet werden.</summary>
    /// <param name="history">Woran der Verlauf wiederzuerkennen ist.</param>
    /// <param name="form">
    /// Ändert sich, sobald dieselben Nachrichten anders lauten, etwa mit verborgenen Namen. Die
    /// gemerkten Stellen passen dann nicht mehr.
    /// </param>
    public void Begin(object history, int form)
    {
        view = history;
        viewForm = form;
        nearest = null;

        // Über den Rand hinausgezogen, zählt die Zeile am Rand.
        var top = ImGui.GetWindowPos().Y;
        mouse = ImGui.GetMousePos();
        mouse.Y = Math.Clamp(mouse.Y, top, top + Math.Max(1, ImGui.GetWindowHeight()) - 1);

        if (owner != history)
            return;

        // Wer schreibt oder woanders ist, meint mit Strg+C nicht mehr diesen Text.
        var left = !held && (ImGui.GetIO().WantTextInput || !ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows));
        if (left || form != ownerForm)
            Clear();
    }

    /// <summary>Der Text einer Nachricht steht gleich hier; was davon markiert ist, wird jetzt hinterlegt.</summary>
    public void Place(long id, Vector2 origin, IReadOnlyList<TextRun> runs)
    {
        if (runs.Count == 0)
            return;

        var text = new PlacedText(id, origin, ImGui.GetTextLineHeight(), runs);
        if (nearest is not { } other || text.DistanceTo(mouse.Y) < other.DistanceTo(mouse.Y))
            nearest = text;

        if (owner != view)
            return;

        var (start, end) = selection.RangeIn(id, runs[^1].End);
        if (start == end)
            return;

        var draw = ImGui.GetWindowDrawList();
        var color = ImGui.GetColorU32(ImGuiCol.TextSelectedBg);
        foreach (var run in runs)
        {
            var from = Math.Max(start, run.Start) - run.Start;
            var to = Math.Min(end, run.End) - run.Start;
            if (from >= to)
                continue;

            var corner = origin + new Vector2(run.X, run.Line * text.LineHeight);
            draw.AddRectFilled(
                corner + new Vector2(Measure(run.Text[..from]), 0),
                corner + new Vector2(Measure(run.Text[..to]), text.LineHeight),
                color);
        }
    }

    /// <summary>
    /// Nimmt die Maus entgegen und kopiert auf Wunsch. Als Letztes im Scrollbereich aufrufen: Was
    /// hier für die Maus angelegt wird, brächte sonst das Scrollen ans Ende durcheinander.
    /// </summary>
    /// <param name="overLink">Die Maus steht auf einem Link.</param>
    /// <param name="selected">Liefert den markierten Text.</param>
    /// <returns>Wahr, wenn beim Ziehen über den oberen Rand zurückgeblättert wird.</returns>
    public bool End(bool overLink, Func<string> selected)
    {
        var scrolledUp = HandleMouse(overLink);
        if (!IsIn(view!))
            return scrolledUp;

        lastDrawTick = Environment.TickCount64;
        if (copyRequested && selected() is { Length: > 0 } text)
            ImGui.SetClipboardText(text);

        copyRequested = false;
        return scrolledUp;
    }

    /// <summary>Der markierte Text in diesen Nachrichten, siehe <see cref="TextSelection.TextIn"/>.</summary>
    public string TextIn(IEnumerable<ChatEntry> entries, Func<ChatEntry, string> textOf) =>
        selection.TextIn(entries, textOf);

    private bool HandleMouse(bool overLink)
    {
        var mine = owner == view;
        var overText = ImGui.IsWindowHovered() && nearest is { } text && text.IsUnder(mouse);
        var (active, pressed) = overText || (mine && held) ? DrawMouseArea(overLink) : (false, false);

        if (pressed && nearest is { } target)
        {
            owner = view;
            ownerForm = viewForm;
            held = true;
            Press(target);
            return false;
        }

        if (!mine)
            return false;

        if (held && active)
            return ImGui.IsMouseDragging(ImGuiMouseButton.Left) && Drag();

        held = false;

        // Ein Klick ins Leere hebt die Markierung auf, ein Griff an die Bildlaufleiste nicht.
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered() && !ImGui.IsAnyItemHovered())
            Clear();

        return false;
    }

    /// <summary>
    /// Ein unsichtbarer Knopf über dem Verlauf: Ohne ihn verschöbe das Ziehen das Fenster. Er ist nur
    /// da, wenn die Maus auf Text steht; an jeder freien Stelle lässt sich das Fenster weiter ziehen.
    /// </summary>
    private static (bool Active, bool Pressed) DrawMouseArea(bool overLink)
    {
        // Er zählt nicht zum Inhalt, sonst ließe sich der Verlauf weiter scrollen als sein Text.
        var window = ImGuiP.GetCurrentWindow();
        var contentEnd = window.DC.CursorMaxPos;
        var cursor = ImGui.GetCursorPos();

        ImGui.SetCursorScreenPos(ImGui.GetWindowPos());
        ImGui.InvisibleButton("##selecttext", ImGui.GetWindowSize());
        var active = ImGui.IsItemActive();
        var pressed = ImGui.IsItemActivated() && ImGui.IsMouseClicked(ImGuiMouseButton.Left);
        if (active || (ImGui.IsItemHovered() && !overLink))
            ImGui.SetMouseCursor(ImGuiMouseCursor.TextInput);

        ImGui.SetCursorPos(cursor);
        window.DC.CursorMaxPos = contentEnd;
        return (active, pressed);
    }

    /// <summary>Hier beginnt die Markierung; ein Doppelklick markiert gleich das ganze Wort.</summary>
    private void Press(PlacedText target)
    {
        var index = target.IndexAt(mouse);
        var (start, end) = ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)
            ? TextSelection.WordAt(target.Text, index)
            : (index, index);
        selection.Select(new TextPosition(target.Id, start), new TextPosition(target.Id, end));
    }

    /// <summary>Die Markierung folgt der Maus, über den Rand hinaus scrollt der Verlauf mit.</summary>
    private bool Drag()
    {
        if (nearest is { } target)
            selection.Extend(new TextPosition(target.Id, target.IndexAt(mouse)));

        var beyond = ImGui.GetMousePos().Y - mouse.Y;
        if (beyond == 0)
            return false;

        // Mindestens eine Bildschirmzeile, weniger rundet ImGui weg.
        var step = MathF.Max(1, MathF.Abs(beyond) * ScrollPerPixel * ImGui.GetIO().DeltaTime);
        ImGui.SetScrollY(Math.Clamp(ImGui.GetScrollY() + MathF.CopySign(step, beyond), 0, ImGui.GetScrollMaxY()));
        return beyond < 0;
    }

    private void Clear()
    {
        selection.Clear();
        owner = null;
        held = false;
        copyRequested = false;
    }

    private static float Measure(string text) => text.Length == 0 ? 0 : ImGui.CalcTextSize(text).X;

    /// <summary>Eine gezeichnete Nachricht und wo ihre Zeichen stehen.</summary>
    private readonly record struct PlacedText(long Id, Vector2 Origin, float LineHeight, IReadOnlyList<TextRun> Runs)
    {
        private float Bottom => Origin.Y + (Runs[^1].Line + 1) * LineHeight;

        /// <summary>Der Text, wie er dasteht; statt eines Zeilenwechsels ein Leerzeichen.</summary>
        public string Text
        {
            get
            {
                var letters = new char[Runs[^1].End];
                Array.Fill(letters, ' ');
                foreach (var run in Runs)
                    run.Text.CopyTo(0, letters, run.Start, run.Text.Length);

                return new string(letters);
            }
        }

        public float DistanceTo(float y) => MathF.Max(0, MathF.Max(Origin.Y - y, y - Bottom));

        /// <summary>
        /// Ob hier das Markieren beginnt: auf einer Zeile, links bis zum Rand und rechts noch ein
        /// kleines Stück hinter ihrem Ende. Auch die schmale Lücke zur nächsten Nachricht zählt.
        /// </summary>
        public bool IsUnder(Vector2 point)
        {
            if (DistanceTo(point.Y) > MathF.Max(1, ImGui.GetStyle().ItemSpacing.Y / 2))
                return false;

            var line = LineAt(point.Y);
            var right = Origin.X;
            foreach (var run in Runs)
            {
                if (run.Line == line)
                    right = Origin.X + run.X + Measure(run.Text) + LineHeight;
            }

            return point.X <= right;
        }

        public int IndexAt(Vector2 point) => TextLayout.IndexAt(Runs, point.X - Origin.X, LineAt(point.Y), Measure);

        private int LineAt(float y) => Math.Clamp((int)((y - Origin.Y) / LineHeight), 0, Runs[^1].Line);
    }
}
