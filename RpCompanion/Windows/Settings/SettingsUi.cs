using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Ein Knopf in einer Reihe, von denen einer oder mehrere gewählt sind.</summary>
/// <param name="Dot">Farbiger Punkt davor, etwa die Farbe des Kanals.</param>
public readonly record struct Chip(string Label, bool On, Vector4? Dot = null);

/// <summary>
/// Der Baukasten des Einstellungsfensters: Karten mit Schaltern, Reglern und Auswahlknöpfen,
/// alle mit weichen Übergängen. Läuft eine Suche, zeichnet er nur, was dazu passt; eine Karte
/// ohne Treffer erscheint gar nicht erst.
/// </summary>
public sealed class SettingsUi(Motion motion, Action save)
{
    private const float CardPadding = 14;
    private const float RowPadding = 9;
    private const float ControlWidth = 230;

    // Die Karten einer Seite erscheinen kurz nacheinander.
    private const float CardDelay = 0.045f;
    private const float CardDuration = 0.30f;

    private static readonly Vector4 CardColor = new(0.155f, 0.140f, 0.215f, 0.42f);
    private static readonly Vector4 FieldColor = new(0.215f, 0.200f, 0.295f, 0.85f);
    private static readonly Vector4 TextColor = new(0.93f, 0.92f, 0.95f, 1f);

    // Aus dem vorigen Bild: Höhen zum Aufklappen und worauf die Maus stand.
    private readonly Dictionary<uint, float> remembered = [];
    private float age;
    private int cards;
    private Card? card;
    private Action? heading;
    private uint typing;

    // Der Regler, an dem man gerade zieht und dessen Wert noch nicht gilt.
    private (uint Id, int Value)? dragged;

    public Motion Motion => motion;

    public string Search { get; set; } = string.Empty;

    public bool Searching => !string.IsNullOrWhiteSpace(Search);

    /// <summary>So viele Einstellungen passen zur Suche.</summary>
    public int Hits { get; private set; }

    private static float Scale => ImGuiHelpers.GlobalScale;

    /// <summary>Vor dem Inhalt einer Seite aufrufen.</summary>
    /// <param name="pageAge">Sekunden, seit sie aufgeschlagen wurde.</param>
    public void Begin(float pageAge)
    {
        age = pageAge;
        cards = 0;
        Hits = 0;
        heading = null;
    }

    /// <summary>Bei der Suche: Was über den Treffern der nächsten Seite stehen soll, falls es welche gibt.</summary>
    public void HeadResultsWith(Action draw) => heading = draw;

    /// <summary>Der Kopf einer Seite: Symbol, große Überschrift und ein Satz dazu.</summary>
    public void Header(FontAwesomeIcon icon, string title, string about, SettingsFonts fonts)
    {
        var min = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        var entrance = motion.Entrance(age, 0.35f);
        using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * MathF.Max(entrance, 0.01f));

        // Umlaute und der Schein um das Symbol ragen ein Stück über den Bereich hinaus.
        var side = 42 * Scale;
        var tile = new Vector2(side);
        draw.PushClipRect(min - tile / 2, min + new Vector2(ImGui.GetContentRegionAvail().X, side + tile.Y / 2));
        var pulse = motion.Reduced ? 0.5f : 0.5f + 0.5f * MathF.Sin((float)ImGui.GetTime() * 1.8f);
        Glow(draw, min, min + tile, 11 * Scale, Theme.Accent, 0.22f + 0.14f * pulse);
        Gradient(draw, min, min + tile, 11 * Scale, new Vector4(1f, 0.64f, 0.32f, 1f), new Vector4(0.78f, 0.34f, 0.15f, 1f));
        Icon(min + tile / 2, icon, Vector4.One, 1.15f + 0.25f * (1f - entrance));

        // Die Überschrift gleitet neben das Symbol.
        var left = min.X + side + 13 * Scale - 12 * Scale * (1f - entrance);
        using (fonts.PushTitle())
            Text(new Vector2(left, min.Y - 2 * Scale), Vector4.One, title);

        Text(new Vector2(left, min.Y + side - ImGui.GetTextLineHeight() + Scale), Theme.Muted, about);
        draw.PopClipRect();
        ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, side + 6 * Scale));
    }

    /// <summary>
    /// Am Ende eines scrollbaren Bereichs aufrufen: Geht es oben oder unten weiter, läuft der
    /// Inhalt dort weich aus, statt abgeschnitten zu sein.
    /// </summary>
    public static void FadeEdges()
    {
        var height = 22 * Scale;
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        if (ImGui.GetScrollMaxY() > 0)
            max.X -= ImGui.GetStyle().ScrollbarSize;

        // Weit genug gescrollt ist der Verlauf ganz da, dazwischen kommt er allmählich.
        var above = Math.Clamp(ImGui.GetScrollY() / height, 0f, 1f);
        var below = Math.Clamp((ImGui.GetScrollMaxY() - ImGui.GetScrollY()) / height, 0f, 1f);
        var solid = Theme.WindowBackground with { W = 1f };
        var clear = solid with { W = 0f };
        var draw = ImGui.GetWindowDrawList();
        if (above > 0)
            Gradient(draw, min, new Vector2(max.X, min.Y + height), 0, solid with { W = above }, clear);
        if (below > 0)
            Gradient(draw, new Vector2(min.X, max.Y - height), max, 0, clear, solid with { W = below });
    }

    // ---- Karten ----

    /// <summary>
    /// Ein abgesetzter Bereich mit Überschrift. Rahmen und Hintergrund kommen beim Schließen,
    /// erst dann steht die Höhe fest.
    /// </summary>
    public IDisposable BeginCard(FontAwesomeIcon icon, string title) => card = new Card(this, icon, title);

    private sealed class Card(SettingsUi ui, FontAwesomeIcon icon, string title) : IDisposable
    {
        private readonly bool matches = SettingsSearch.Matches(ui.Search, title);
        private bool started;
        private Vector2 min;
        private float width;
        private float entrance;
        private int firstVertex;

        public float Left => min.X + CardPadding * Scale;

        public float Width => width - 2 * CardPadding * Scale;

        public int Rows { get; set; }

        /// <summary>Steht die Überschrift schon für die Suche, gehört alles darin dazu.</summary>
        public bool Matches => matches;

        public void Start()
        {
            if (started)
                return;

            started = true;
            ui.heading?.Invoke();
            ui.heading = null;

            // Jede Karte zählt für sich, sonst teilten sich gleich benannte Teile ihre Bewegung.
            ImGui.PushID(title);
            min = ImGui.GetCursorScreenPos();
            width = ImGui.GetContentRegionAvail().X;
            entrance = ui.Motion.Entrance(ui.age - ui.cards++ * CardDelay, CardDuration);

            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * MathF.Max(entrance, 0.01f));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);

            var draw = ImGui.GetWindowDrawList();
            firstVertex = draw.VtxBuffer.Size;
            draw.ChannelsSplit(2);
            draw.ChannelsSetCurrent(1);

            var line = ImGui.GetTextLineHeight();
            var y = min.Y + 11 * Scale;
            Icon(new Vector2(Left + 8 * Scale, y + line / 2), icon, Theme.Accent);
            Text(new Vector2(Left + 24 * Scale, y), Theme.Gold, title);
            ImGui.SetCursorScreenPos(new Vector2(Left, y + line + 5 * Scale));
        }

        public void Dispose()
        {
            ui.card = null;
            if (!started)
                return;

            var max = new Vector2(min.X + width, ImGui.GetCursorScreenPos().Y + 6 * Scale);
            var draw = ImGui.GetWindowDrawList();
            var hovered = ui.Motion.To(
                ImGui.GetID("card"),
                ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(min, max),
                9f);

            draw.ChannelsSetCurrent(0);
            var rounding = 10 * Scale;
            draw.AddRectFilled(min, max, Color(CardColor), rounding);
            draw.AddRect(min, max, Color(Theme.Gold, 0.10f + 0.16f * hovered), rounding, ImDrawFlags.None, Scale);
            draw.ChannelsMerge();

            // Nur das Bild rutscht herein: Anklicken und Scrollen richten sich schon nach der Ruhelage.
            if (entrance < 1f)
                Shift(draw, firstVertex, new Vector2(0, (1f - entrance) * 18 * Scale));

            ImGui.PopStyleVar(2);
            ImGui.PopID();
            ImGui.SetCursorScreenPos(max with { X = min.X });
            ImGui.Dummy(new Vector2(width, 4 * Scale));
        }
    }

    /// <summary>Verschiebt alles, was seit dem Punkt gezeichnet wurde.</summary>
    private static unsafe void Shift(ImDrawListPtr draw, int firstVertex, Vector2 offset)
    {
        ref var vertices = ref draw.VtxBuffer;
        for (var i = firstVertex; i < vertices.Size; i++)
            vertices.Data[i].Pos += offset;
    }

    /// <summary>
    /// Ob etwas mit diesen Texten zu sehen ist. Zeichnet dann auch die Karte darum, falls es das
    /// Erste darin ist.
    /// </summary>
    public bool Shows(params ReadOnlySpan<string?> texts)
    {
        if (card is null)
            throw new InvalidOperationException("Einstellungen stehen immer in einer Karte.");

        if (Searching)
        {
            if (!card.Matches && !SettingsSearch.Matches(Search, texts))
                return false;

            Hits++;
        }

        card.Start();
        return true;
    }

    /// <summary>
    /// Unterpunkte, die sich auf- und zuklappen. Bei der Suche sind sie immer offen, sonst
    /// fände man sie nicht.
    /// </summary>
    public Reveal BeginReveal(string id, bool open) => new(this, ImGui.GetID($"reveal{id}"), open);

    public sealed class Reveal : IDisposable
    {
        private readonly SettingsUi ui;
        private readonly uint id;
        private readonly float part;
        private readonly Vector2 start;

        internal Reveal(SettingsUi ui, uint id, bool open)
        {
            this.ui = ui;
            this.id = id;
            part = ui.Searching ? 1f : ui.Motion.To(id, open, 13f);
            if (!Visible || part >= 1f)
                return;

            start = ImGui.GetCursorScreenPos();
            var height = ui.remembered.GetValueOrDefault(id) * part;
            ImGui.PushClipRect(
                start - new Vector2(CardPadding * Scale, 0), start + new Vector2(10000, height), true);
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * part);
        }

        /// <summary>Gerade ist etwas davon zu sehen.</summary>
        public bool Visible => part > 0.004f;

        public void Dispose()
        {
            if (!Visible || part >= 1f)
                return;

            ImGui.PopStyleVar();
            ImGui.PopClipRect();
            var height = ui.remembered[id] = ImGui.GetCursorScreenPos().Y - start.Y;
            ImGui.SetCursorScreenPos(start + new Vector2(0, height * part));
        }
    }

    // ---- Zeilen ----

    private readonly record struct Row(Vector2 Min, Vector2 Size, Vector2 Control);

    /// <summary>
    /// Links Bezeichnung und Erklärung, rechts Platz für das Bedienelement. Wird es eng, steht
    /// die Erklärung unter beidem, und ist es sehr schmal, rutscht das Element nach unten.
    /// </summary>
    private Row DrawRow(string label, string? hint, Vector2 control, float highlight = 0)
    {
        var min = ImGui.GetCursorScreenPos() with { X = card!.Left };
        var width = card.Width;
        var gap = 14 * Scale;
        var stacked = control.X > 60 * Scale && width - control.X - gap < 170 * Scale;
        var textWidth = stacked || control.X <= 0 ? width : width - control.X - gap;
        var padding = RowPadding * Scale;
        var below = hint is not null && !stacked && textWidth < 300 * Scale && ImGui.CalcTextSize(hint).X > 2 * textWidth;
        var hintWidth = below ? width : textWidth;

        var labelHeight = ImGui.CalcTextSize(label, false, textWidth).Y;
        var hintHeight = hint is null ? 0 : ImGui.CalcTextSize(hint, false, hintWidth).Y + 2 * Scale;
        var textHeight = labelHeight + hintHeight;
        var beside = below ? MathF.Max(labelHeight, control.Y) : 0;
        var inner = stacked ? textHeight + 6 * Scale + control.Y
            : below ? beside + hintHeight
            : MathF.Max(textHeight, control.Y);
        var size = new Vector2(width, inner + 2 * padding);

        var draw = ImGui.GetWindowDrawList();
        var edge = new Vector2(8 * Scale, 0);
        if (card.Rows++ > 0)
            draw.AddLine(min, min + new Vector2(width, 0), Color(Theme.Gold, 0.07f), Scale);

        if (highlight > 0)
            draw.AddRectFilled(min - edge, min + size + edge, Color(Vector4.One, 0.035f * highlight), 7 * Scale);

        var top = min.Y + padding;
        var labelTop = top + (stacked ? 0 : below ? (beside - labelHeight) / 2 : (inner - textHeight) / 2);
        Text(new Vector2(min.X, labelTop), TextColor, label, textWidth);
        if (hint is not null)
        {
            var hintTop = below ? top + beside : labelTop + labelHeight;
            Text(new Vector2(min.X, hintTop + 2 * Scale), Theme.Muted, hint, hintWidth);
        }

        var place = stacked
            ? new Vector2(min.X, top + textHeight + 6 * Scale)
            : new Vector2(min.X + width - control.X, top + ((below ? beside : inner) - control.Y) / 2);
        return new Row(min, size, place);
    }

    private static void EndRow(Row row) => ImGui.SetCursorScreenPos(row.Min + new Vector2(0, row.Size.Y));

    /// <summary>Ein Schalter; die ganze Zeile lässt sich anklicken.</summary>
    public bool Toggle(string label, bool value, Action<bool> apply, string? hint = null)
    {
        if (!Shows(label, hint))
            return false;

        using var id = ImRaii.PushId(label);
        var size = new Vector2(40, 22) * Scale;
        var hover = ImGui.GetID("hover");
        var row = DrawRow(label, hint, size, motion.To(hover, remembered.GetValueOrDefault(hover)));

        ImGui.SetCursorScreenPos(row.Min);
        var clicked = ImGui.InvisibleButton("##row", row.Size);
        remembered[hover] = ImGui.IsItemHovered() ? 1 : 0;
        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        if (clicked)
        {
            value = !value;
            apply(value);
            save();
        }

        DrawSwitch(
            row.Control, size, motion.To(ImGui.GetID("on"), value, 16f),
            motion.To(ImGui.GetID("press"), ImGui.IsItemActive(), 20f));
        EndRow(row);
        return clicked;
    }

    private static void DrawSwitch(Vector2 min, Vector2 size, float on, float press)
    {
        var draw = ImGui.GetWindowDrawList();
        var radius = size.Y / 2;
        if (on > 0)
            Glow(draw, min, min + size, radius, Theme.Accent, 0.30f * on);

        draw.AddRectFilled(min, min + size, Color(Vector4.Lerp(FieldColor, Theme.Accent, on)), radius);
        draw.AddRect(min, min + size, Color(Vector4.One, 0.08f), radius, ImDrawFlags.None, Scale);

        // Gedrückt wird der Knopf etwas breiter, zur Mitte hin.
        var knob = radius - 3 * Scale;
        var stretch = 4 * Scale * press;
        var x = min.X + radius + (size.X - 2 * radius) * on;
        var from = new Vector2(x - knob - stretch * on, min.Y + radius - knob);
        var to = new Vector2(x + knob + stretch * (1 - on), min.Y + radius + knob);
        draw.AddRectFilled(from + new Vector2(0, Scale), to + new Vector2(0, Scale), Color(Vector4.Zero, 0.30f), knob);
        draw.AddRectFilled(from, to, Color(Vector4.Lerp(new Vector4(0.72f, 0.70f, 0.78f, 1f), Vector4.One, on)), knob);
    }

    public bool Slider(
        string label, ref int value, int min, int max, string format, string? hint = null, Action? touched = null)
    {
        if (!Shows(label, hint))
            return false;

        var current = value;
        var grab = MathF.Max((TrackWidth - 4 * Scale) / (max - min + 1), ImGui.GetStyle().GrabMinSize);
        var changed = DrawSlider(
            label, hint, (value - min) / (float)(max - min), Format(format, value), grab, touched,
            id => ImGui.SliderInt(id, ref current, min, max, format, ImGuiSliderFlags.AlwaysClamp));
        value = current;
        return changed;
    }

    /// <summary>
    /// Ein Regler, dessen Wert erst beim Loslassen gilt: für alles, was beim Ziehen schon
    /// Schaden anrichtete oder zu lange dauerte.
    /// </summary>
    public void SliderOnRelease(
        string label, int value, int min, int max, string format, Action<int> apply, string? hint = null)
    {
        var id = ImGui.GetID(label);
        var current = dragged is { } drag && drag.Id == id ? drag.Value : value;
        if (Slider(label, ref current, min, max, format, hint))
            dragged = (id, current);

        if (dragged?.Id != id || ImGui.IsAnyItemActive())
            return;

        dragged = null;
        if (current == value)
            return;

        apply(current);
        save();
    }

    public bool Slider(string label, ref float value, float min, float max, string format, string? hint = null)
    {
        if (!Shows(label, hint))
            return false;

        var current = value;
        var changed = DrawSlider(
            label, hint, (value - min) / (max - min), Format(format, value), ImGui.GetStyle().GrabMinSize, null,
            id => ImGui.SliderFloat(id, ref current, min, max, format, ImGuiSliderFlags.AlwaysClamp));
        value = current;
        return changed;
    }

    private static float TrackWidth => (ControlWidth - 62) * Scale;

    /// <summary>
    /// Ein Regler, dahinter der von ImGui: Er ist unsichtbar, regelt aber Ziehen, Tastatur und
    /// die Eingabe mit Strg+Klick. Gespeichert wird beim Loslassen.
    /// </summary>
    /// <param name="grab">Breite des unsichtbaren Griffs; danach richtet sich, wo unser Knopf steht.</param>
    private bool DrawSlider(
        string label, string? hint, float part, string text, float grab, Action? touched, Func<string, bool> slider)
    {
        using var pushed = ImRaii.PushId(label);
        var height = 24 * Scale;
        var row = DrawRow(label, hint, new Vector2(ControlWidth * Scale, height));
        var id = ImGui.GetID("##slider");
        var isTyping = typing == id;

        ImGui.SetCursorScreenPos(row.Control);
        ImGui.SetNextItemWidth(TrackWidth);
        bool changed;
        using (ImRaii.PushColor(ImGuiCol.FrameBg, 0u, !isTyping)
            .Push(ImGuiCol.FrameBgHovered, 0u, !isTyping)
            .Push(ImGuiCol.FrameBgActive, 0u, !isTyping)
            .Push(ImGuiCol.SliderGrab, 0u)
            .Push(ImGuiCol.SliderGrabActive, 0u)
            .Push(ImGuiCol.Text, 0u, !isTyping))
        {
            using var frame = ImRaii.PushStyle(
                ImGuiStyleVar.FramePadding, new Vector2(6 * Scale, (height - ImGui.GetTextLineHeight()) / 2));
            changed = slider("##slider");
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
            save();

        var active = ImGui.IsItemActive();
        typing = active && ImGui.GetIO().WantTextInput ? id : isTyping ? 0 : typing;
        var hover = motion.To(ImGui.GetID("hover"), active || ImGui.IsItemHovered());
        if (active || ImGui.IsItemHovered())
            touched?.Invoke();

        if (!isTyping)
        {
            var draw = ImGui.GetWindowDrawList();
            var y = row.Control.Y + height / 2;
            var left = row.Control.X + 2 * Scale;
            var usable = TrackWidth - 4 * Scale;
            var x = left + grab / 2 + (usable - grab) * Math.Clamp(part, 0f, 1f);
            var thick = 2.5f * Scale;

            draw.AddRectFilled(
                new Vector2(left, y - thick), new Vector2(left + usable, y + thick), Color(FieldColor), thick);
            draw.AddRectFilled(new Vector2(left, y - thick), new Vector2(x, y + thick), Color(Theme.Accent), thick);
            draw.AddCircleFilled(new Vector2(x, y), (7 + 5 * hover) * Scale, Color(Theme.Accent, 0.22f * hover));
            draw.AddCircleFilled(new Vector2(x, y), (7 + hover) * Scale, Color(Vector4.One));
            draw.AddCircleFilled(new Vector2(x, y), 3 * Scale, Color(Theme.Accent));
        }

        var width = ImGui.CalcTextSize(text).X;
        Text(
            new Vector2(row.Control.X + ControlWidth * Scale - width, row.Control.Y + (height - ImGui.GetTextLineHeight()) / 2),
            Vector4.Lerp(Theme.Gold, Vector4.One, hover), text);
        EndRow(row);
        return changed;
    }

    /// <summary>Das Zahlenformat von ImGui, soweit die Regler es benutzen.</summary>
    public static string Format(string format, float value) => format
        .Replace("%d", value.ToString("0", CultureInfo.CurrentCulture), StringComparison.Ordinal)
        .Replace("%.0f", value.ToString("0", CultureInfo.CurrentCulture), StringComparison.Ordinal)
        .Replace("%.1f", value.ToString("0.0", CultureInfo.CurrentCulture), StringComparison.Ordinal)
        .Replace("%%", "%", StringComparison.Ordinal);

    /// <summary>Eine Auswahlliste.</summary>
    /// <param name="entries">Bezeichnung, ob sie gewählt ist und was beim Wählen geschieht.</param>
    /// <returns>Falsch, wenn sie nicht zur Suche passt und deshalb fehlt.</returns>
    public bool Combo(
        string label, string current, IEnumerable<(string Label, bool Selected, Action Choose)> entries, string? hint = null)
    {
        if (!Shows(label, hint))
            return false;

        using var id = ImRaii.PushId(label);
        var size = new Vector2(ControlWidth * Scale, ImGui.GetFrameHeight());
        var row = DrawRow(label, hint, size);
        ImGui.SetCursorScreenPos(row.Control);
        ImGui.SetNextItemWidth(size.X);

        // In der Liste gelten wieder normale Abstände.
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(8, 6) * Scale);
        bool open;
        using (var combo = ImRaii.Combo("##combo", current, ImGuiComboFlags.NoArrowButton))
        {
            open = combo.Success;
            if (open)
            {
                foreach (var (name, selected, choose) in entries)
                {
                    if (!ImGui.Selectable(name, selected))
                        continue;

                    choose();
                    save();
                }
            }
        }

        // Der Winkel dreht sich, solange die Liste offen ist.
        var turn = motion.To(ImGui.GetID("open"), open) * MathF.PI;
        var center = row.Control + new Vector2(size.X - 15 * Scale, size.Y / 2);
        Chevron(center, turn, Color(Theme.Gold));
        EndRow(row);
        return true;
    }

    /// <summary>Ein Textfeld; gespeichert wird beim Verlassen.</summary>
    public void TextField(string label, string value, int length, Action<string> apply, string? hint = null)
    {
        if (!Shows(label, hint))
            return;

        using var id = ImRaii.PushId(label);
        var size = new Vector2(ControlWidth * Scale, ImGui.GetFrameHeight());
        var row = DrawRow(label, hint, size);
        ImGui.SetCursorScreenPos(row.Control);
        ImGui.SetNextItemWidth(size.X);

        // Was schon drinsteht, darf das Feld nie abschneiden.
        if (ImGui.InputText(
                "##text", ref value, Math.Max(length, Encoding.UTF8.GetByteCount(value) + 1), ImGuiInputTextFlags.CallbackAlways,
                (ImGuiInputTextCallbackDataPtr data) => FieldCallback.Run(data)))
        {
            apply(StrayCharacters.Clean(value));
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
            save();

        var focus = motion.To(ImGui.GetID("focus"), ImGui.IsItemActive());
        ImGui.GetWindowDrawList().AddRect(
            row.Control, row.Control + size, Color(Theme.Accent, 0.8f * focus), 6 * Scale, ImDrawFlags.None, 1.5f * Scale);
        EndRow(row);
    }

    /// <summary>Nur Text: eine Bezeichnung mit Erklärung, darunter folgt meist etwas Eigenes.</summary>
    public void Label(string label, string? hint = null) => EndRow(DrawRow(label, hint, Vector2.Zero));

    /// <summary>Eine Tastenkombination mit dem, was sie bewirkt.</summary>
    public void Keys(string label, string? hint, params ReadOnlySpan<string> keys)
    {
        if (!Shows(label, hint))
            return;

        var gap = 5 * Scale;
        var height = ImGui.GetTextLineHeight() + 8 * Scale;
        var width = -gap;
        foreach (var key in keys)
            width += KeyWidth(key) + gap;

        var row = DrawRow(label, hint, new Vector2(width, height));
        var draw = ImGui.GetWindowDrawList();
        var x = row.Control.X;
        foreach (var key in keys)
        {
            var min = new Vector2(x, row.Control.Y);
            var max = min + new Vector2(KeyWidth(key), height);
            draw.AddRectFilled(min + new Vector2(0, 2 * Scale), max + new Vector2(0, 2 * Scale), Color(Vector4.Zero, 0.45f), 5 * Scale);
            draw.AddRectFilled(min, max, Color(FieldColor), 5 * Scale);
            draw.AddRect(min, max, Color(Theme.Gold, 0.35f), 5 * Scale, ImDrawFlags.None, Scale);
            Text(min + new Vector2(8, 4) * Scale, Theme.Gold, key);
            x = max.X + gap;
        }

        EndRow(row);

        static float KeyWidth(string key) => ImGui.CalcTextSize(key).X + 16 * Scale;
    }

    /// <summary>Eine Zeile, die beim Anklicken woandershin führt.</summary>
    public bool Link(string label, string? hint = null)
    {
        using var id = ImRaii.PushId(label);
        var hover = ImGui.GetID("hover");
        var over = motion.To(hover, remembered.GetValueOrDefault(hover));
        var row = DrawRow(label, hint, new Vector2(16, 16) * Scale, over);
        ImGui.SetCursorScreenPos(row.Min);
        var clicked = ImGui.InvisibleButton("##link", row.Size);
        remembered[hover] = ImGui.IsItemHovered() ? 1 : 0;
        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        Chevron(
            row.Control + new Vector2(8 + 3 * over, 8) * Scale, -MathF.PI / 2,
            Color(Vector4.Lerp(Theme.Muted, Theme.Accent, over)));
        EndRow(row);
        return clicked;
    }

    // ---- Auswahlknöpfe ----

    /// <summary>Knöpfe nebeneinander, bei Bedarf in mehreren Zeilen.</summary>
    /// <returns>Welcher angeklickt wurde, sonst -1.</returns>
    public int Chips(string id, params IReadOnlyList<Chip> chips)
    {
        using var pushed = ImRaii.PushId(id);
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos() with { X = card!.Left };
        var height = ImGui.GetTextLineHeight() + 10 * Scale;
        var gap = 6 * Scale;
        var position = start;
        var clicked = -1;

        for (var i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            var dot = chip.Dot is null ? 0 : 14 * Scale;
            var padding = 11 * Scale;
            var size = new Vector2(ImGui.CalcTextSize(chip.Label).X + dot + 2 * padding, height);
            if (position.X > start.X && position.X + size.X > start.X + card.Width)
                position = new Vector2(start.X, position.Y + height + gap);

            using var one = ImRaii.PushId(i);
            ImGui.SetCursorScreenPos(position);
            if (ImGui.InvisibleButton("##chip", size))
                clicked = i;

            var over = motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered());
            var on = motion.To(ImGui.GetID("on"), chip.On, 16f);
            if (ImGui.IsItemHovered())
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

            // Gedrückt gibt der Knopf etwas nach.
            var inset = new Vector2(1.5f * Scale * motion.To(ImGui.GetID("press"), ImGui.IsItemActive(), 24f));
            var min = position + inset;
            var max = position + size - inset;
            if (on > 0)
                Glow(draw, min, max, height / 2, Theme.Accent, 0.18f * on);

            var fill = Vector4.Lerp(FieldColor, Theme.Accent with { W = 0.92f }, on);
            draw.AddRectFilled(min, max, Color(Vector4.Lerp(fill, Vector4.One, 0.08f * over)), height / 2);
            draw.AddRect(min, max, Color(Theme.Gold, 0.10f + 0.30f * over), height / 2, ImDrawFlags.None, Scale);

            var x = position.X + padding;
            if (chip.Dot is { } color)
            {
                var center = new Vector2(x + 4 * Scale, position.Y + height / 2);
                draw.AddCircleFilled(center, (3.2f + 1.2f * on) * Scale, Color(color, 0.45f + 0.55f * on));
                draw.AddCircle(center, (4.6f + 1f * on) * Scale, Color(Vector4.One, 0.55f * on), 0, Scale);
                x += dot;
            }

            Text(
                new Vector2(x, position.Y + 5 * Scale),
                Vector4.Lerp(Vector4.Lerp(Theme.Muted, TextColor, 0.45f + 0.55f * over), Vector4.One, on), chip.Label);
            position.X += size.X + gap;
        }

        ImGui.SetCursorScreenPos(new Vector2(start.X, position.Y + height + RowPadding * Scale));
        return clicked;
    }

    /// <summary>Ein Hinweis, abgesetzt vom Rest der Karte.</summary>
    public void Note(string text, FontAwesomeIcon icon = FontAwesomeIcon.Lightbulb)
    {
        if (!Shows(text))
            return;

        var min = ImGui.GetCursorScreenPos() with { X = card!.Left } + new Vector2(0, 6 * Scale);
        var indent = 30 * Scale;
        var height = ImGui.CalcTextSize(text, false, card.Width - indent - 10 * Scale).Y + 16 * Scale;
        var max = min + new Vector2(card.Width, height);
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, max, Color(Theme.Gold, 0.055f), 7 * Scale);
        draw.AddRectFilled(
            min, new Vector2(min.X + 3 * Scale, max.Y), Color(Theme.Gold, 0.55f), 7 * Scale, ImDrawFlags.RoundCornersLeft);
        Icon(min + new Vector2(16 * Scale, 8 * Scale + ImGui.GetTextLineHeight() / 2), icon, Theme.Gold, 0.85f);
        Text(
            min + new Vector2(indent, 8 * Scale), Vector4.Lerp(Theme.Muted, TextColor, 0.45f), text,
            card.Width - indent - 10 * Scale);
        ImGui.SetCursorScreenPos(new Vector2(min.X, max.Y + 7 * Scale));
    }

    /// <summary>So breit und hoch wird <see cref="Button"/>.</summary>
    public static Vector2 ButtonSize(string label, bool hasIcon = false) => new(
        ImGui.CalcTextSize(label).X + (hasIcon ? 22 : 0) * Scale + 24 * Scale, ImGui.GetTextLineHeight() + 12 * Scale);

    /// <summary>Ein Knopf an der Cursorposition.</summary>
    /// <param name="strong">Hervorgehoben, in der Farbe des Plugins.</param>
    public bool Button(string label, FontAwesomeIcon icon = FontAwesomeIcon.None, bool strong = false, bool enabled = true)
    {
        using var id = ImRaii.PushId(label);
        using var disabled = ImRaii.Disabled(!enabled);
        var min = ImGui.GetCursorScreenPos();
        var hasIcon = icon != FontAwesomeIcon.None;
        var size = ButtonSize(label, hasIcon);
        var clicked = ImGui.InvisibleButton("##button", size);
        var over = motion.To(ImGui.GetID("hover"), enabled && ImGui.IsItemHovered());
        var press = motion.To(ImGui.GetID("press"), ImGui.IsItemActive(), 24f);
        if (enabled && ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        var draw = ImGui.GetWindowDrawList();
        var inset = new Vector2(1.5f * Scale * press);
        var from = min + inset;
        var to = min + size - inset;
        var rounding = 7 * Scale;
        Glow(draw, from, to, rounding, Theme.Accent, 0.28f * over);
        draw.AddRectFilled(
            from, to, Color(Vector4.Lerp(strong ? Theme.Accent : FieldColor, strong ? Theme.Gold : Theme.Accent, (strong ? 0.25f : 0.75f) * over)),
            rounding);
        draw.AddRect(from, to, Color(Theme.Gold, 0.18f + 0.4f * over), rounding, ImDrawFlags.None, Scale);

        var x = min.X + 12 * Scale;
        if (hasIcon)
        {
            Icon(new Vector2(x + 7 * Scale, min.Y + size.Y / 2), icon, Vector4.Lerp(Theme.Gold, Vector4.One, strong ? 1 : over), 0.9f);
            x += 22 * Scale;
        }

        Text(new Vector2(x, min.Y + 6 * Scale), Vector4.Lerp(TextColor, Vector4.One, over), label);
        return clicked && enabled;
    }

    /// <summary>Knöpfe unter den Zeilen einer Karte beginnen hier.</summary>
    public void PlaceButton()
    {
        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() with { X = card!.Left } + new Vector2(0, 4 * Scale));
    }

    /// <summary>Nach einem Knopf: weiter unter ihm.</summary>
    public void AfterButton() =>
        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() with { X = card!.Left } + new Vector2(0, RowPadding * Scale));

    /// <summary>So breit ist der Inhalt der Karte.</summary>
    public float Width => card!.Width;

    /// <summary>
    /// Platz für etwas selbst Gezeichnetes über die ganze Breite der Karte; danach geht es
    /// darunter weiter.
    /// </summary>
    public Vector2 Canvas(float height)
    {
        var min = ImGui.GetCursorScreenPos() with { X = card!.Left } + new Vector2(0, 4 * Scale);
        ImGui.SetCursorScreenPos(min + new Vector2(0, height + RowPadding * Scale));
        return min;
    }

    // ---- Zeichnen ----

    /// <summary>Eine Farbe mit der Deckkraft, die gerade gilt.</summary>
    public static uint Color(Vector4 color) => ImGui.GetColorU32(color);

    public static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });

    /// <summary>Text an eine Stelle; Spielereingaben werden nie als Format-String gelesen.</summary>
    public static void Text(Vector2 position, Vector4 color, string text, float wrap = 0)
    {
        // Auf ganze Pixel, sonst wirkt er verwaschen.
        position = new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize(), position, Color(color), text, wrap);
    }

    public static void Icon(Vector2 center, FontAwesomeIcon icon, Vector4 color, float size = 1f)
    {
        var text = icon.ToIconString();
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var position = center - ImGui.CalcTextSize(text) * size / 2;
        ImGui.GetWindowDrawList().AddText(
            ImGui.GetFont(), ImGui.GetFontSize() * size,
            new Vector2(MathF.Round(position.X), MathF.Round(position.Y)), Color(color), text);
    }

    /// <summary>
    /// Eine gerundete Fläche mit Farbverlauf. ImGui kann nur eines von beidem, deshalb werden
    /// die Ecken der fertigen Fläche nachgefärbt.
    /// </summary>
    public static unsafe void Gradient(
        ImDrawListPtr draw, Vector2 min, Vector2 max, float rounding, Vector4 from, Vector4 to,
        bool horizontal = false, ImDrawFlags corners = ImDrawFlags.None)
    {
        ref var vertices = ref draw.VtxBuffer;
        var first = vertices.Size;
        draw.AddRectFilled(min, max, Color(Vector4.One), rounding, corners);
        for (var i = first; i < vertices.Size; i++)
        {
            ref var vertex = ref vertices.Data[i];
            var part = horizontal ? (vertex.Pos.X - min.X) / (max.X - min.X) : (vertex.Pos.Y - min.Y) / (max.Y - min.Y);
            var color = Vector4.Lerp(from, to, Math.Clamp(part, 0f, 1f));

            // Am weichen Rand ist die Fläche durchsichtig, das bleibt so.
            vertex.Col = ImGui.ColorConvertFloat4ToU32(color with { W = color.W * (vertex.Col >> 24) / 255f });
        }
    }

    /// <summary>Ein weicher Schein um eine Fläche.</summary>
    public static void Glow(ImDrawListPtr draw, Vector2 min, Vector2 max, float rounding, Vector4 color, float strength)
    {
        if (strength <= 0.004f)
            return;

        const int Layers = 4;
        for (var i = Layers; i > 0; i--)
        {
            var grow = new Vector2(1.6f * i * Scale);
            draw.AddRectFilled(min - grow, max + grow, Color(color, strength / Layers), rounding + grow.X);
        }
    }

    /// <summary>Ein Winkel nach unten, um seine Mitte gedreht.</summary>
    public static void Chevron(Vector2 center, float turn, uint color)
    {
        var arm = 4 * Scale;
        Vector2 At(float x, float y) => center + new Vector2(
            x * MathF.Cos(turn) - y * MathF.Sin(turn), x * MathF.Sin(turn) + y * MathF.Cos(turn));

        var draw = ImGui.GetWindowDrawList();
        draw.PathLineTo(At(-arm, -arm / 2));
        draw.PathLineTo(At(0, arm / 2));
        draw.PathLineTo(At(arm, -arm / 2));
        draw.PathStroke(color, ImDrawFlags.None, 1.8f * Scale);
    }
}
