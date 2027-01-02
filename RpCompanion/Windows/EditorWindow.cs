using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Das Schreibfenster: ein verschiebbares, mehrzeiliges Eingabefeld, das schon beim
/// Tippen färbt. Oben stehen Kanal und Zahl der Nachrichten, Enter sendet, Escape
/// schließt. Es bearbeitet denselben Entwurf wie die Eingabezeile.
/// </summary>
public sealed class EditorWindow : FramedWindow
{
    private const string TextBoxId = "##editor";

    private const ImGuiWindowFlags BaseFlags =
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    private readonly ChatInputBar inputBar;
    private readonly Func<bool> isEnabled;
    private readonly Func<bool> isVisible;
    private readonly ChatScreenAreas areas;
    private readonly InputCompletion completion;
    private readonly SuggestionKeys suggestionKeys;
    private readonly SpellMarks spellMarks;
    private readonly ChatFonts fonts;
    private readonly Func<Look> look;

    private ChatTab? target;
    private bool focusRequested;
    private bool wasActive;

    // Nach einem Klick in die Liste ist das Feld kurz verlassen; so viele Bilder bleibt sie offen.
    private int keepSuggestions;

    // Der Entwurf, wie ihn das Feld zuletzt hatte.
    private string fieldText = string.Empty;
    private int? caretTarget;
    private int caret;
    private double caretMovedAt;

    public EditorWindow(
        ChatInputBar inputBar,
        Func<bool> isEnabled,
        Func<bool> isVisible,
        ChatScreenAreas areas,
        InputCompletion completion,
        ChatFonts fonts,
        WindowTitleFont titleFont,
        Func<Look> look)
        : base("RP Editor###RpCompanionEditor", titleFont)
    {
        this.inputBar = inputBar;
        this.isEnabled = isEnabled;
        this.isVisible = isVisible;
        this.areas = areas;
        this.completion = completion;
        suggestionKeys = new SuggestionKeys(completion);
        spellMarks = new SpellMarks(completion);
        this.fonts = fonts;
        this.look = look;

        Flags = BaseFlags;
        Size = new Vector2(460, 170);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(310, 120),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        // Escape behandelt das Textfeld selbst.
        RespectCloseHotkey = false;
    }

    /// <summary>Öffnet das Fenster zum Schreiben, mit dem Cursor am Ende.</summary>
    public void Write()
    {
        IsOpen = true;
        focusRequested = true;
    }

    /// <summary>Jeden Frame vom Chatfenster aufgerufen: Das Fenster folgt dem gewählten Tab.</summary>
    public void Follow(ChatTab tab)
    {
        target = tab;
        if (!isEnabled())
            IsOpen = false;
    }

    public override bool DrawConditions() => isVisible();

    protected override Look Look => look();

    public override void PreDraw()
    {
        // Beim ersten Mal in der Mitte, danach dort, wohin man es geschoben hat.
        ImGui.SetNextWindowPos(ImGui.GetMainViewport().GetCenter(), ImGuiCond.FirstUseEver, new Vector2(0.5f, 0.5f));
        base.PreDraw();
    }

    public override void Draw()
    {
        ChatWindow.ReportArea(areas, "editor");
        using var font = fonts.Push(0);

        if (target is null)
            return;

        DrawHeader(target);
        DrawTextBox(target, ImGui.GetContentRegionAvail());
    }

    /// <summary>Links wohin der Text geht, rechts wie viel es wird, dazu das Schließkreuz.</summary>
    private void DrawHeader(ChatTab tab)
    {
        var error = inputBar.Draft.Length > 0 ? inputBar.SplitFor(tab).Error : null;
        var counter = inputBar.CounterFor(tab);
        if (Theme.GameLook)
        {
            DrawGameHeader(tab, counter, error);
            return;
        }

        var scale = ImGuiHelpers.GlobalScale;
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(IsEmote(tab) ? ChatColors.Emote : ChatColors.Speech, inputBar.TargetLabel(tab));

        var closeWidth = ImGui.GetFrameHeight();
        var right = ImGui.GetWindowContentRegionMax().X;

        ImGui.SameLine(right - closeWidth - ImGui.CalcTextSize(counter).X - 8 * scale);
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(error is null ? Theme.Muted : ChatColors.Error, counter);
        if (error is not null && ImGui.IsItemHovered())
            ShowError(error);

        ImGui.SameLine(right - closeWidth);
        if (ImGui.Button("×##close", new Vector2(closeWidth, closeWidth)))
            IsOpen = false;
    }

    /// <summary>Spiel-Look: dasselbe in der Titelzeile eines Fensters, wie es sie im Spiel gibt.</summary>
    private void DrawGameHeader(ChatTab tab, string counter, string? error)
    {
        DrawGameFrame(ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows));
        var (button, side, _) = GameButtons(1);
        ImGui.SetCursorPos(button);
        if (ChatTabStrip.DrawIconButton("##close", FontAwesomeIcon.Times, side, false, null))
            IsOpen = false;

        // Der Titel endet vor der Zahl; ein langer Name wird abgeschnitten.
        var scale = ImGuiHelpers.GlobalScale;
        var min = ImGui.GetWindowPos();
        var bottom = min.Y + GameHeaderHeight;
        var right = min.X + button.X - 9 * scale;
        var left = right - ImGui.CalcTextSize(counter).X;
        ImGui.PushClipRect(min, new Vector2(left - 9 * scale, bottom), true);
        var title = inputBar.TargetLabel(tab).TrimEnd('.', ' ');
        var (_, baseline) = DrawGameTitle(GameTitleStart, title, IsEmote(tab) ? ChatColors.Emote : GameTitle);
        ImGui.PopClipRect();

        DrawGameSubtitle(left, baseline, counter, error is null ? GameSubtitle : ChatColors.Error);
        if (error is not null && ImGui.IsWindowHovered()
            && ImGui.IsMouseHoveringRect(new Vector2(left, min.Y), new Vector2(right, bottom), false))
        {
            ShowError(error);
        }

        EndGameHeader();
    }

    private static void ShowError(string error)
    {
        using var tooltip = ImRaii.Tooltip();
        ImGui.TextUnformatted(error);
    }

    /// <summary>Spiel-Look: das Feld wie die Antwortzeile im Messenger; ImGui selbst zeichnet dann keines.</summary>
    private IDisposable? GameField(Vector2 size)
    {
        if (!Theme.GameLook)
            return null;

        var min = ImGui.GetCursorScreenPos();
        GameChrome.DrawWindowField(ImGui.GetWindowDrawList(), min, min + size, wasActive);
        return ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(9, 6) * ImGuiHelpers.GlobalScale);
    }

    private void DrawTextBox(ChatTab tab, Vector2 size)
    {
        using var field = GameField(size);
        var style = ImGui.GetStyle();
        var wrapWidth = size.X - style.FramePadding.X * 2 - style.ScrollbarSize - 4 * ImGuiHelpers.GlobalScale;
        static float Measure(string text) => ImGui.CalcTextSize(text).X;

        var fieldId = ImGui.GetID(TextBoxId);
        var before = inputBar.Draft;
        var text = SoftWrap.Apply(before, wrapWidth, Measure);
        var replaced = ChatInputBar.ReleaseOutdatedField(TextBoxId, fieldText, before);
        focusRequested |= replaced;

        if (focusRequested && !ChatInputBar.IsEnterHeld())
        {
            focusRequested = false;
            caretTarget ??= int.MaxValue;
            ImGui.SetWindowFocus();
            ImGui.SetKeyboardFocusHere();
        }

        // Unsichtbar: Den Text zeichnen wir selbst, siehe InputTextPainter.
        using (ImRaii.PushColor(ImGuiCol.Text, Vector4.Zero).Push(ImGuiCol.FrameBg, Vector4.Zero, Theme.GameLook))
        {
            var clipboard = ChatInputBar.PreparePaste(wasActive);
            var beforeCopy = wasActive && IsCopying() ? ImGui.GetClipboardText() : null;
            suggestionKeys.Take(wasActive);

            // Umschalt+Mausrad verschöbe sonst Auswahl und Mausklicks gegen den Text.
            ImGuiP.SetNextWindowScroll(new Vector2(0, -1));
            ImGui.InputTextMultiline(
                TextBoxId,
                ref text,
                MessageSplitter.MaxInputChars * 4,
                size,
                // Enter sendet; Strg+Enter ergäbe einen Umbruch, den das Spiel nicht kennt.
                ImGuiInputTextFlags.CallbackAlways | ImGuiInputTextFlags.CtrlEnterForNewLine
                    | ImGuiInputTextFlags.CallbackCompletion,
                (ImGuiInputTextCallbackDataPtr data) => FieldCallback.Run(data, d => OnTextEvent(d, fieldId, wrapWidth)));
            suggestionKeys.GiveBack();
            if (clipboard is not null)
                ImGui.SetClipboardText(clipboard);

            // Mitkopierte Umbrüche macht nur die Breite dieses Fensters. Woanders eingefügt, stünde
            // der Text in mehreren Zeilen.
            if (beforeCopy is not null && ImGui.GetClipboardText() is var copied && copied != beforeCopy)
                ImGui.SetClipboardText(copied.ReplaceLineEndings(" "));
        }

        var active = ImGui.IsItemActive();
        var left = ImGui.IsItemDeactivated();
        var cancelled = left && ImGui.IsKeyPressed(ImGuiKey.Escape);
        var send = left && !cancelled && !replaced
            && (ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false));

        // Escape würde sonst alles seit dem Anklicken verwerfen.
        var draft = cancelled ? before : text.Replace("\r", string.Empty).Replace('\n', ' ');
        if (left)
            draft = StrayCharacters.Clean(draft);

        inputBar.Draft = draft;
        fieldText = draft;

        DrawText(tab, SoftWrap.Apply(draft, wrapWidth, Measure), active, fieldId, inputBar.SplitPointsFor(tab));
        DrawSuggestions(draft, active);

        if (cancelled)
            IsOpen = false;
        else if (send)
            Send(tab);
    }

    /// <summary>Unter dem Fenster, damit beim Schreiben nichts verdeckt wird.</summary>
    private void DrawSuggestions(string draft, bool active)
    {
        var drawn = active || wasActive || --keepSuggestions >= 0;
        wasActive = active;
        if (active)
            completion.Update(draft, caret);

        if (active || !drawn)
            keepSuggestions = 0;

        if (!drawn)
        {
            completion.Close();
            return;
        }

        // Ein Klick in die Liste nimmt dem Feld den Fokus, deshalb zählt auch das Bild danach.
        var position = ImGui.GetWindowPos();
        var picked = SuggestionList.Draw(completion, position, position + ImGui.GetWindowSize(), above: false);
        if (picked < 0)
            return;

        // Ohne Änderung hat der Klick eine Kategorie geöffnet; dort geht es weiter.
        var edit = completion.Pick(draft, picked);
        inputBar.Draft = edit?.ApplyTo(draft) ?? draft;
        caretTarget = edit?.CaretAfter ?? caret;
        keepSuggestions = completion.ChoosesPhrase ? SuggestionList.FramesToRefocus : 0;
        focusRequested = true;
    }

    private static bool IsCopying()
    {
        var io = ImGui.GetIO();
        return (io.KeyCtrl && (ImGui.IsKeyPressed(ImGuiKey.C) || ImGui.IsKeyPressed(ImGuiKey.X) || ImGui.IsKeyPressed(ImGuiKey.Insert)))
            || (io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Delete));
    }

    private unsafe void OnTextEvent(ImGuiInputTextCallbackDataPtr data, uint fieldId, float wrapWidth)
    {
        SuggestionList.OnInputEvent(completion, data);

        // Alt+Pfeil blättert durch Gesendetes; ohne Alt bewegen die Pfeile den Cursor.
        if (ImGui.GetIO().KeyAlt)
        {
            var entry = ImGui.IsKeyPressed(ImGuiKey.UpArrow) ? inputBar.OlderEntry()
                : ImGui.IsKeyPressed(ImGuiKey.DownArrow) ? inputBar.NewerEntry()
                : null;

            if (entry is not null)
            {
                data.DeleteChars(0, data.BufTextLen);
                data.InsertChars(0, entry);
            }
        }

        // Umbrüche direkt im Feld setzen. Als Änderung gemeldet, merkte ImGui sich jeden als eigenen
        // Schritt, und Strg+Z käme nie daran vorbei.
        if (SoftWrap.Apply(data.BufTextSpan, wrapWidth, text => ImGui.CalcTextSize(text).X) && !data.BufDirty)
        {
            var state = ImGuiP.GetInputTextState(fieldId);
            SoftWrap.CopyBreaks(data.BufTextSpan, new Span<ushort>(state.TextW.Data, state.CurLenW));

            // In einem schmaler gezogenen Fenster rutscht der Cursor in eine andere Zeile.
            state.CursorFollow = true;
        }

        ChatInputBar.PlaceCaret(data, ref caretTarget);

        var position = Encoding.UTF8.GetCharCount(data.BufTextSpan[..data.CursorPos]);
        if (position != caret)
        {
            caret = position;
            caretMovedAt = ImGui.GetTime();
        }
    }

    private bool IsEmote(ChatTab tab) =>
        HighlightSegmenter.Input(inputBar.Draft, SendChannels.IsEmote(tab.SendCommand)).IsEmote;

    /// <summary>Zeichnet Text und Cursor im selben Scrollbereich, in dem das Feld liegt.</summary>
    /// <param name="splitPoints">Wo die Teile nach dem ersten beginnen; der Umbruch ändert keine Stelle.</param>
    private void DrawText(ChatTab tab, string wrapped, bool active, uint fieldId, IReadOnlyList<int> splitPoints)
    {
        var padding = ImGui.GetStyle().FramePadding;

        // Was breiter als das Fenster ist, schiebt das Feld seitlich; wir ziehen mit.
        var scrolledX = 0f;
        if (active)
        {
            var state = ImGuiP.GetInputTextState(fieldId);
            if (!state.IsNull)
                scrolledX = state.ScrollX;
        }

        // Öffnet den Scrollbereich des Textfelds erneut, um hineinzuzeichnen.
        using var child = ImRaii.Child(TextBoxId);
        if (!child.Success)
            return;

        var (isEmote, segments) = HighlightSegmenter.Input(
            wrapped, SendChannels.IsEmote(tab.SendCommand), tab.RpColors, ChatColors.QuotesEverywhere);
        var normal = ImGui.GetColorU32(isEmote ? ChatColors.Emote : ChatColors.Speech);
        var highlighted = ImGui.GetColorU32(isEmote ? ChatColors.Speech : ChatColors.Emote);

        var clipMin = ImGui.GetWindowPos();
        var clipMax = clipMin + ImGui.GetWindowSize();
        var origin = clipMin + padding - new Vector2(scrolledX, ImGui.GetScrollY());
        var lineHeight = ImGui.GetTextLineHeight();
        var lines = wrapped.Split('\n');
        var misspelled = spellMarks.Find(inputBar.Draft, active ? caret : null, caretMovedAt);
        var lineStart = 0;

        for (var number = 0; number < lines.Length; number++)
        {
            var line = lines[number];
            var position = origin + new Vector2(0, number * lineHeight);

            // Nur zeichnen, was zu sehen ist.
            if (position.Y + lineHeight >= clipMin.Y && position.Y <= clipMax.Y)
            {
                InputTextPainter.DrawLine(
                    position, line, lineStart, segments, normal, highlighted, clipMin, clipMax);

                spellMarks.DrawLine(position, line, lineStart, misspelled, active, clipMin, clipMax);

                if (active && caret >= lineStart && caret <= lineStart + line.Length)
                    InputTextPainter.DrawCaret(position, line, caret - lineStart, normal, caretMovedAt);

                DrawSplitPoints(position, line, lineStart, splitPoints);
            }

            lineStart += line.Length + 1;
        }
    }

    /// <summary>Ein goldener Strich, wo ein neuer Teil beginnt; darüber steht, der wievielte.</summary>
    private static void DrawSplitPoints(Vector2 position, string line, int lineStart, IReadOnlyList<int> splitPoints)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var height = ImGui.GetTextLineHeight();
        var draw = ImGui.GetWindowDrawList();
        var color = ImGui.GetColorU32(Theme.Gold with { W = 0.9f });

        for (var i = 0; i < splitPoints.Count; i++)
        {
            var column = splitPoints[i] - lineStart;
            if (column < 0 || column >= line.Length)
                continue;

            var x = position.X + ImGui.CalcTextSize(line[..column]).X - 2 * scale;
            var top = new Vector2(x - 2 * scale, position.Y);
            var bottom = new Vector2(x + 2 * scale, position.Y + height);
            draw.AddLine(new Vector2(x, position.Y + scale), new Vector2(x, position.Y + height - scale), color, 2 * scale);

            if (ImGui.IsMouseHoveringRect(top, bottom))
                ImGui.SetTooltip(L.PartStartsHere(i + 2, splitPoints.Count + 1));
        }
    }

    private void Send(ChatTab tab)
    {
        // Enter bei leerem Feld schließt nur, wie im Spiel.
        if (!string.IsNullOrWhiteSpace(inputBar.Draft))
        {
            // Was nicht gesendet werden kann, bleibt stehen.
            if (inputBar.SplitFor(tab).Error is not null)
            {
                Write();
                return;
            }

            // Wer gleich weiterschreiben will, behält das Fenster.
            if (inputBar.Submit(tab) && inputBar.KeepFocus)
            {
                Write();
                return;
            }
        }

        IsOpen = false;
    }
}
