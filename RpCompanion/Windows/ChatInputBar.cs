using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Die Eingabezeile: Kanalwahl, mitfärbendes Textfeld und Byte-Zähler.</summary>
public sealed class ChatInputBar(ChatSender chatSender, Action saveConfiguration)
{
    // In Bytes: reicht für 10000 Zeichen auch mit Umlauten und Sonderzeichen.
    private const int InputBufferSize = MessageSplitter.MaxInputChars * 4;

    private const int PreviewLines = 7;

    // Das Aufteilen langer Texte nur neu rechnen, wenn sich etwas geändert hat.
    private (string Text, SplitResult Result)? cachedSplit;

    // Ob der Text breiter als das Eingabefeld ist (Stand des letzten Frames).
    private bool overflows;

    private readonly InputHistory history = new();

    // Jedes Flüstergespräch hat seinen eigenen Entwurf, alle anderen Tabs teilen sich einen
    // (Schlüssel ""). So landet Privates nicht versehentlich in einem öffentlichen Kanal.
    private readonly Dictionary<string, string> parkedDrafts = [];
    private string draftKey = string.Empty;
    private string sentFrom = string.Empty;
    private bool inputActive;
    private bool cursorToEnd;
    private string input = string.Empty;
    private string? error;
    private (string Text, string Draft, Task<string?> Result)? pendingSend;
    private bool focusRequested;

    /// <summary>Platz, den der Bereich am unteren Fensterrand braucht.</summary>
    public float HeightFor(ChatTab tab) => ImGui.GetFrameHeightWithSpacing()
        + (error is null ? 0 : ImGui.GetTextLineHeightWithSpacing())
        + (chatSender.IsSending ? ImGui.GetFrameHeightWithSpacing() : 0)
        + (ShowsPreview(tab) ? PreviewHeight + ImGui.GetStyle().ItemSpacing.Y : 0);

    private static float PreviewHeight => ImGui.GetTextLineHeightWithSpacing() * PreviewLines;

    public void Focus() => focusRequested = true;

    public void Insert(string text)
    {
        var combined = GamePlaceholders.Insert(input, text);

        // Verdrängter Entwurf bleibt mit Pfeil hoch erreichbar.
        if (!combined.Contains(input, StringComparison.Ordinal))
            history.Add(input);

        input = combined;
        focusRequested = true;
    }

    /// <summary>Holt den Entwurf, der zum Tab gehört. Vor dem Zeichnen aufrufen.</summary>
    public void Select(ChatTab tab)
    {
        var key = SendChannels.IsTell(tab.SendCommand) ? tab.SendCommand : string.Empty;
        if (key == draftKey)
            return;

        parkedDrafts[draftKey] = input;
        input = parkedDrafts.GetValueOrDefault(key, string.Empty);
        parkedDrafts.Remove(key);
        draftKey = key;
        error = null;
    }

    /// <summary>Beim Ausloggen: Ein anderer Charakter soll nichts davon sehen.</summary>
    public void Reset()
    {
        input = string.Empty;
        error = null;
        history.Clear();
        parkedDrafts.Clear();
        draftKey = string.Empty;
    }

    public void Draw(ChatTab tab)
    {
        HandleSendResult();

        if (ShowsPreview(tab))
            DrawPreview(tab);

        DrawProgress();

        if (error is not null)
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, ChatColors.Error);
            Theme.Wrapped(error);
        }

        DrawChannelButton(tab);

        var split = SplitFor(tab);
        var counter = split.Parts.Count > 1
            ? $"{input.Length}/{MessageSplitter.MaxInputChars} ({L.MessageCount(split.Parts.Count)})"
            : $"{input.Length}/{MessageSplitter.MaxInputChars}";

        // Der Zähler erscheint erst, wenn die Länge eine Rolle spielt.
        var showCounter = input.Length >= 200 || split.Parts.Count > 1;

        ImGui.SameLine();
        ImGui.SetNextItemWidth(
            showCounter ? -(ImGui.CalcTextSize(counter).X + ImGui.GetStyle().ItemSpacing.X) : -1f);

        if (focusRequested)
        {
            ImGui.SetWindowFocus();
            ImGui.SetKeyboardFocusHere();
            focusRequested = false;

            // ImGui markiert beim Fokussieren alles; der nächste Tastendruck würde es überschreiben.
            cursorToEnd = true;
        }

        if (DrawHighlightedInput(tab))
            Submit(tab);

        if (!showCounter && split.Error is null)
            return;

        ImGui.SameLine();
        if (split.Error is not null && input.Length > 0)
        {
            ImGui.TextColored(ChatColors.Error, counter);
            if (ImGui.IsItemHovered())
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextUnformatted(split.Error);
            }
        }
        else
        {
            ImGui.TextDisabled(counter);
        }
    }

    private SplitResult SplitFor(ChatTab tab)
    {
        var text = SendChannels.Compose(input, tab.SendCommand);
        if (cachedSplit is not { } cached || cached.Text != text)
        {
            cached = (text, MessageSplitter.Split(text));
            cachedSplit = cached;
        }

        return cached.Result;
    }

    // Bei langem Text oder mehreren Teilen: Das einzeilige Feld zeigt nicht mehr alles.
    private bool ShowsPreview(ChatTab tab) =>
        input.Length > 0 && (overflows || SplitFor(tab).Parts.Count > 1);

    /// <summary>Der ganze Text umbrochen und gefärbt, als ein Block wie später im Verlauf.</summary>
    private void DrawPreview(ChatTab tab)
    {
        using var child = ImRaii.Child("##preview", new Vector2(0, PreviewHeight), true);
        if (!child.Success)
            return;

        var wasAtBottom = ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 1f;
        var (isEmote, segments) = HighlightSegmenter.Input(SendChannels.Compose(input, tab.SendCommand));
        ChatMessageRenderer.DrawColored(
            segments,
            isEmote ? ChatColors.Emote : ChatColors.Speech,
            isEmote ? ChatColors.Speech : ChatColors.Emote);

        // Beim Tippen am Ende bleiben, außer der Nutzer hat hochgescrollt.
        if (wasAtBottom)
            ImGui.SetScrollHereY(1f);
    }

    private void DrawProgress()
    {
        if (!chatSender.IsSending)
            return;

        if (ImGui.Button(L.Cancel))
            _ = chatSender.CancelAsync();

        ImGui.SameLine();
        ImGui.TextDisabled(L.SendingPart(chatSender.SentParts, chatSender.TotalParts));
    }

    /// <summary>
    /// Zeigt, wohin Text in diesem Tab geht. Hat der Tab einen festen Kanal, ändert
    /// die Auswahl den Tab, sonst den Kanal des Spiels.
    /// </summary>
    private void DrawChannelButton(ChatTab tab)
    {
        // Im Gespräch steht der Empfänger fest.
        if (SendChannels.IsTell(tab.SendCommand))
        {
            if (ImGui.Button($"{SendChannels.LabelFor(tab.SendCommand)}###channel"))
                focusRequested = true;

            return;
        }

        var isFixed = tab.SendCommand.Length > 0;
        var label = isFixed ? SendChannels.LabelFor(tab.SendCommand) : chatSender.CurrentChannelLabel;

        if (ImGui.Button($"{(label.Length > 0 ? label : L.Channel)}###channel"))
            ImGui.OpenPopup("##channels");

        using var popup = ImRaii.Popup("##channels");
        if (!popup.Success)
            return;

        if (isFixed)
        {
            if (ImGui.Selectable(L.UseGameChannel))
            {
                tab.SendCommand = string.Empty;
                saveConfiguration();
            }

            ImGui.Separator();
        }

        foreach (var channel in SendChannels.All)
        {
            if (!isFixed && !channel.CanSwitchGameChannel)
                continue;

            if (!ImGui.Selectable($"{channel.Label}  ({channel.Command})"))
                continue;

            if (isFixed)
            {
                tab.SendCommand = channel.Command;
                saveConfiguration();
            }
            else
            {
                // Ein Kanalbefehl ohne Text wechselt nur den Kanal.
                _ = chatSender.SendAsync(channel.Command);
            }

            focusRequested = true;
        }
    }

    /// <summary>
    /// Eingabefeld, das schon beim Tippen färbt. ImGui kennt je Feld nur eine
    /// Textfarbe: Es zeichnet den Text in der Grundfarbe, die hervorgehobenen
    /// Stellen werden deckungsgleich darübergelegt. Cursor und Auswahl bleiben so erhalten.
    /// </summary>
    /// <returns>true, wenn die Eingabe mit Enter abgeschlossen wurde.</returns>
    private bool DrawHighlightedInput(ChatTab tab)
    {
        var emoteByDefault = tab.SendCommand == "/em";
        var isEmote = HighlightSegmenter.Input(input, emoteByDefault).IsEmote;

        using (ImRaii.PushColor(ImGuiCol.Text, isEmote ? ChatColors.Emote : ChatColors.Speech))
        {
            var clipboard = PreparePaste();

            // Ohne EnterReturnsTrue, damit "input" bei jedem Tastendruck aktuell ist.
            ImGui.InputTextWithHint(
                "##input",
                SendChannels.IsTell(tab.SendCommand) ? L.WhisperHint(tab.Name) : L.InputHint,
                ref input,
                InputBufferSize,
                ImGuiInputTextFlags.CallbackHistory | ImGuiInputTextFlags.CallbackAlways,
                OnInputEvent);

            if (clipboard is not null)
                ImGui.SetClipboardText(clipboard);
        }

        inputActive = ImGui.IsItemActive();

        var submitted = ImGui.IsItemDeactivated()
            && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));

        overflows = ImGui.CalcTextSize(input).X
            > ImGui.GetItemRectSize().X - ImGui.GetStyle().FramePadding.X * 2;

        DrawHighlights(emoteByDefault);
        return submitted;
    }

    /// <summary>
    /// Vor dem Einfügen mehrzeiliger Texte die Umbrüche durch Leerzeichen ersetzen.
    /// </summary>
    /// <returns>Der ursprüngliche Inhalt der Zwischenablage zum Wiederherstellen, sonst null.</returns>
    private string? PreparePaste()
    {
        var io = ImGui.GetIO();
        var pasting = inputActive
            && ((io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.V)) || (io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Insert)));
        if (!pasting)
            return null;

        var original = ImGui.GetClipboardText();
        if (string.IsNullOrEmpty(original) || original.AsSpan().IndexOfAny('\r', '\n') < 0)
            return null;

        ImGui.SetClipboardText(PasteText.Flatten(original));
        return original;
    }

    /// <summary>
    /// Pfeil hoch/runter blättert durch Gesendetes; nach dem Fokussieren geht der Cursor ans Ende.
    /// </summary>
    private int OnInputEvent(ImGuiInputTextCallbackDataPtr data)
    {
        if (data.EventFlag != ImGuiInputTextFlags.CallbackHistory)
        {
            if (cursorToEnd)
            {
                cursorToEnd = false;
                data.CursorPos = data.BufTextLen;
                data.SelectionStart = data.BufTextLen;
                data.SelectionEnd = data.BufTextLen;
            }

            return 0;
        }

        var entry = data.EventKey switch
        {
            ImGuiKey.UpArrow => history.Older(input),
            ImGuiKey.DownArrow => history.Newer(),
            _ => null,
        };

        if (entry is not null)
        {
            data.DeleteChars(0, data.BufTextLen);
            data.InsertChars(0, entry);
        }

        return 0;
    }

    private void DrawHighlights(bool emoteByDefault)
    {
        var (isEmote, segments) = HighlightSegmenter.Input(input, emoteByDefault);
        if (!segments.Any(segment => segment.IsHighlighted))
            return;

        var frameMin = ImGui.GetItemRectMin();
        var frameMax = ImGui.GetItemRectMax();
        var textOrigin = frameMin + ImGui.GetStyle().FramePadding;

        // Langer Text ist nur bei aktivem Feld seitlich verschoben.
        if (ImGui.IsItemActive())
        {
            var state = ImGuiP.GetInputTextState(ImGuiP.GetItemID());
            if (!state.IsNull)
                textOrigin.X -= state.ScrollX;
        }

        var drawList = ImGui.GetWindowDrawList();
        var color = ImGui.GetColorU32(isEmote ? ChatColors.Speech : ChatColors.Emote);
        var start = 0;

        foreach (var segment in segments)
        {
            var end = start + segment.Text.Length;
            if (segment.IsHighlighted)
            {
                var left = Math.Max(frameMin.X, textOrigin.X + ImGui.CalcTextSize(input[..start]).X);
                var right = Math.Min(frameMax.X, textOrigin.X + ImGui.CalcTextSize(input[..end]).X);
                if (left < right)
                {
                    // Immer den ganzen Text zeichnen und nur den Abschnitt sichtbar lassen:
                    // So liegen die Zeichen exakt auf denen des Eingabefelds.
                    drawList.PushClipRect(new Vector2(left, frameMin.Y), new Vector2(right, frameMax.Y), true);

                    // Zweimal, damit an den Kanten nicht die Grundfarbe durchschimmert.
                    drawList.AddText(textOrigin, color, input);
                    drawList.AddText(textOrigin, color, input);
                    drawList.PopClipRect();
                }
            }

            start = end;
        }
    }

    private void Submit(ChatTab tab)
    {
        // Enter bei leerem Feld verlässt nur die Eingabe, wie im Spiel.
        if (string.IsNullOrWhiteSpace(input) || pendingSend is not null)
            return;

        error = null;
        var message = SendChannels.Compose(input, tab.SendCommand);

        // Geflüstertes samt Empfänger merken, damit es beim Zurückblättern privat bleibt.
        history.Add(SendChannels.IsTell(tab.SendCommand) ? message : input);

        sentFrom = draftKey;
        pendingSend = (input, draftKey, chatSender.SendAsync(message));
        input = string.Empty;
    }

    private void HandleSendResult()
    {
        if (chatSender.TakeAbort() is { } abort)
        {
            error = abort.Reason;

            // Den Rest zurückgeben, aber nichts überschreiben, was inzwischen getippt wurde.
            if (DraftOf(sentFrom).Length == 0)
                SetDraft(sentFrom, abort.Unsent);
        }

        if (pendingSend is not { Result.IsCompleted: true } pending)
            return;

        pendingSend = null;

        var result = pending.Result.IsCompletedSuccessfully
            ? pending.Result.Result
            : L.SendFailed;
        if (result is null)
            return;

        // Abgelehnten Text zurückgeben, damit er nicht verloren geht.
        error = result;
        SetDraft(pending.Draft, pending.Text);
        focusRequested = true;
    }

    private string DraftOf(string key) => key == draftKey ? input : parkedDrafts.GetValueOrDefault(key, string.Empty);

    private void SetDraft(string key, string text)
    {
        if (key == draftKey)
            input = text;
        else
            parkedDrafts[key] = text;
    }
}
