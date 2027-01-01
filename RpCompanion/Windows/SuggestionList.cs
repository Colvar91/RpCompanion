using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Die Vorschläge zu einem Eingabefeld, in einem eigenen Fenster darüber oder darunter.</summary>
public static class SuggestionList
{
    private const int MaxRows = InputCompletion.MaxRows;
    private const int MaxDetailLines = 8;

    /// <summary>So viele Bilder darf es höchstens dauern, bis das Feld nach einem Klick wieder aktiv ist.</summary>
    public const int FramesToRefocus = 10;

    /// <summary>
    /// Im Rückruf des Textfelds aufrufen: Tab öffnet die Begriffe oder setzt den nächsten Befehl
    /// ein, ein mit Enter ausgesuchter Begriff kommt in den Text, und ein angeknabberter
    /// verschwindet ganz.
    /// </summary>
    public static void OnInputEvent(InputCompletion completion, ImGuiInputTextCallbackDataPtr data)
    {
        var tab = data.EventFlag == ImGuiInputTextFlags.CallbackCompletion;

        // Strg+Tab wechselt den Chat-Tab.
        var io = ImGui.GetIO();
        if (tab ? io.KeyCtrl || io.KeyAlt : !completion.HasAccepted && !completion.HasRequest && !HasPhrase(data))
            return;

        // Das große Feld bricht mit Zeilenwechseln um, im Entwurf sind es Leerzeichen.
        var text = Encoding.UTF8.GetString(data.BufTextSpan).Replace('\n', ' ');
        var caret = Encoding.UTF8.GetCharCount(data.BufTextSpan[..data.CursorPos]);
        if (!tab && completion.TakeRequest() is { } clicked && clicked <= text.Length)
        {
            SetCaret(data, Encoding.UTF8.GetByteCount(text.AsSpan(0, clicked)));
            completion.Step(text, clicked, 1);
            return;
        }

        if (io.KeyCtrl && (ImGui.IsKeyPressed(ImGuiKey.Z) || ImGui.IsKeyPressed(ImGuiKey.Y)))
            completion.Undone = text;

        var accepted = tab ? null : completion.TakeAccepted(text);
        if (!tab && accepted is null && text == completion.Undone)
            return;

        completion.Undone = null;
        var change = tab ? completion.Step(text, caret, io.KeyShift ? -1 : 1) : accepted ?? PhraseBook.Repair(text, caret);
        if (change is not { } edit)
            return;

        var start = Encoding.UTF8.GetByteCount(text.AsSpan(0, edit.Start));
        if (edit.Length > 0)
            data.DeleteChars(start, Encoding.UTF8.GetByteCount(text.AsSpan(edit.Start, edit.Length)));
        if (edit.Text.Length > 0)
            data.InsertChars(start, edit.Text);

        // Beim Ausbessern schiebt schon das Löschen den Cursor richtig mit.
        if (tab || accepted is not null)
            SetCaret(data, start + Encoding.UTF8.GetByteCount(edit.Text));
    }

    /// <summary>Setzt den Cursor, ohne etwas zu markieren.</summary>
    public static void SetCaret(ImGuiInputTextCallbackDataPtr data, int bytes) =>
        data.CursorPos = data.SelectionStart = data.SelectionEnd = bytes;

    // U+E040 und U+E041 beginnen in UTF-8 gleich.
    private static bool HasPhrase(ImGuiInputTextCallbackDataPtr data) => data.BufTextSpan.IndexOf("\uE040"u8[..2]) >= 0;

    /// <param name="min">Linke obere Ecke dessen, woran die Liste hängt.</param>
    /// <param name="max">Rechte untere Ecke.</param>
    /// <param name="above">Lieber darüber; ohne Platz auf der anderen Seite.</param>
    /// <returns>Der angeklickte Eintrag, sonst -1.</returns>
    public static int Draw(InputCompletion completion, Vector2 min, Vector2 max, bool above)
    {
        if (!completion.IsOpen)
            return -1;

        var scale = ImGuiHelpers.GlobalScale;
        var padding = ImGui.GetStyle().WindowPadding;
        var line = ImGui.GetTextLineHeight();
        var rowHeight = line + 4 * scale;
        var gap = 4 * scale;

        // Der Hinweis unten und die Zahl daneben müssen nebeneinander passen.
        var footer = ImGui.CalcTextSize(HintFor(completion)).X + ImGui.CalcTextSize("  000/000").X + 2 * padding.X;
        var width = Math.Max(max.X - min.X, Math.Max(340 * scale, footer));
        var inner = width - 2 * padding.X;
        var rows = Math.Min(completion.Items.Count, MaxRows);
        var rowsHeight = rows > 0 ? rows * rowHeight + gap + line : 0;

        // Nach der größten möglichen Höhe entschieden: Sonst spränge die Liste beim Blättern
        // auf die andere Seite, sobald eine Erklärung dazukommt.
        var screen = ScreenClamp.ScreenOf(min, max - min);
        var roomOver = min.Y - gap - screen.Position.Y;
        var roomUnder = screen.Position.Y + screen.Size.Y - max.Y - gap;
        var full = 2 * padding.Y + MaxRows * rowHeight + 2 * gap + (MaxDetailLines + 1) * line;
        var over = above ? roomOver >= full || roomOver >= roomUnder : roomUnder < full && roomOver > roomUnder;

        // Die Erklärung nimmt, was übrig ist; weniger als eine Zeile hilft niemandem.
        var details = completion.Explained?.Details ?? string.Empty;
        var detailHeight = details.Length == 0
            ? 0
            : Math.Min(
                Math.Min(ImGui.CalcTextSize(details, false, inner).Y, MaxDetailLines * line) + gap,
                (over ? roomOver : roomUnder) - 2 * padding.Y - rowsHeight);
        if (detailHeight < line)
        {
            detailHeight = 0;
            details = string.Empty;
        }

        if (rows == 0 && details.Length == 0)
            return -1;

        var height = 2 * padding.Y + detailHeight + rowsHeight;
        var top = over ? min.Y - gap - height : max.Y + gap;
        var left = Math.Max(screen.Position.X, Math.Min(min.X, screen.Position.X + screen.Size.X - width));

        ImGui.SetNextWindowPos(new Vector2(left, top));
        ImGui.SetNextWindowSize(new Vector2(width, height));

        // Deckend: Darunter liegt der Verlauf.
        using var background = ImRaii.PushColor(ImGuiCol.WindowBg, Theme.SolidBackground);
        const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking;

        var picked = -1;
        if (ImGui.Begin("##rpsuggestions", Flags))
        {
            // Sonst läge es nach einem Klick in den Chat dahinter.
            ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
            picked = DrawContent(completion, rows, details, inner, rowHeight, gap);
        }

        ImGui.End();
        return picked;
    }

    private static int DrawContent(
        InputCompletion completion, int rows, string details, float width, float rowHeight, float gap)
    {
        var picked = -1;
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var line = ImGui.GetTextLineHeight();

        var wheel = ImGui.GetIO().MouseWheel;
        if (wheel != 0 && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            completion.Scroll(-Math.Sign(wheel) * Math.Max(1, (int)MathF.Round(Math.Abs(wheel) * 3)));

        for (var i = 0; i < rows; i++)
        {
            var index = completion.First + i;
            var item = completion.Items[index];
            var min = start + new Vector2(0, i * rowHeight);
            var max = min + new Vector2(width, rowHeight);
            var hovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem)
                && ImGui.IsMouseHoveringRect(min, max);

            if (index == completion.Selected || hovered)
            {
                // Weiß deckt stärker als Orange, deshalb im Spiel-Look schwächer.
                var strength = index == completion.Selected ? 0.30f : 0.15f;
                draw.AddRectFilled(
                    min, max,
                    ImGui.GetColorU32(Theme.Selection with { W = Theme.GameLook ? strength * 0.7f : strength }),
                    Theme.SmallRounding);
            }

            // Beim Drücken, nicht beim Loslassen: Der Klick nimmt dem Textfeld den Fokus.
            if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                picked = index;

            var text = min + new Vector2(6 * ImGuiHelpers.GlobalScale, (rowHeight - line) / 2);
            draw.PushClipRect(min, max, true);
            draw.AddText(text, index == completion.Selected ? ImGui.GetColorU32(Theme.Gold) : ImGui.GetColorU32(ImGuiCol.Text), item.Label);
            draw.AddText(
                text + new Vector2(ImGui.CalcTextSize(item.Label).X + 14 * ImGuiHelpers.GlobalScale, 0), ImGui.GetColorU32(Theme.Muted), item.Summary);
            draw.PopClipRect();
        }

        var bottom = start + new Vector2(0, rows * rowHeight);
        if (details.Length > 0)
        {
            var area = ImGui.GetWindowPos() + ImGui.GetWindowSize() - ImGui.GetStyle().WindowPadding;
            draw.PushClipRect(bottom, area with { Y = rows > 0 ? area.Y - line : area.Y }, true);
            ImGui.SetCursorScreenPos(bottom + new Vector2(0, rows > 0 ? gap : 0));
            Theme.Wrapped(details);
            draw.PopClipRect();
        }

        if (rows > 0)
        {
            var footer = ImGui.GetWindowPos() + new Vector2(
                ImGui.GetStyle().WindowPadding.X, ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - line);
            var count = completion.Selected >= 0
                ? $"{completion.Selected + 1}/{completion.Items.Count}"
                : completion.Items.Count.ToString();
            draw.AddText(footer, ImGui.GetColorU32(Theme.Muted), HintFor(completion));
            draw.AddText(
                footer + new Vector2(width - ImGui.CalcTextSize(count).X, 0), ImGui.GetColorU32(Theme.Muted), count);
        }

        return picked;
    }

    private static string HintFor(InputCompletion completion) =>
        completion.ShowsCategories ? L.CategoryHint
        : completion.ChoosesPhrase ? L.PhraseHint
        : L.SuggestionHint;
}
