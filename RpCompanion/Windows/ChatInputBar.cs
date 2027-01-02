using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Die Eingabezeile: Kanalwahl, mitfärbendes Textfeld und Byte-Zähler. Jedes Fenster hat
/// seine eigene; was in einem Gespräch oder im Chat gesendet wurde, kennen sie alle.
/// </summary>
public sealed class ChatInputBar(
    ChatSender chatSender, Action saveConfiguration, InputCompletion completion, InputHistory history)
{
    // In Bytes: reicht für 10000 Zeichen auch mit Umlauten und Sonderzeichen.
    private const int InputBufferSize = MessageSplitter.MaxInputChars * 4;

    private const string InputId = "##input";

    // Höchstens so viele Zeilen und nie mehr als ein Drittel des Chatfensters.
    private const int PreviewLines = 7;

    // Wird es eng, bleiben vom Verlauf so viele Zeilen stehen.
    private const int HistoryLines = 2;

    // Schmaler, in Knopfbreiten, soll das Feld durch den Neulings-Knopf nicht werden.
    private const int NarrowField = 4;

    // Höhe der Vorschau und der Fehlermeldung in diesem Bild, berechnet in HeightFor.
    private float previewHeight;
    private float errorHeight;
    private (string Text, float Width, ImFontPtr Font, int Lines)? cachedLines;

    // Das Aufteilen langer Texte nur neu rechnen, wenn sich etwas geändert hat.
    private (string Text, ContinuationMark Mark, SplitResult Result)? cachedSplit;

    // Ob der Text breiter als das Eingabefeld ist (Stand des letzten Frames).
    private bool overflows;

    private readonly SuggestionKeys suggestionKeys = new(completion);
    private readonly SpellMarks spellMarks = new(completion);

    // Nach einem Klick in die Liste ist das Feld kurz verlassen; so viele Bilder bleibt sie offen.
    private int keepSuggestions;

    // Jedes Flüstergespräch hat seinen eigenen Entwurf, alle anderen Tabs teilen sich einen
    // (Schlüssel ""). So landet Privates nicht versehentlich in einem öffentlichen Kanal.
    private readonly Dictionary<string, string> parkedDrafts = [];
    private readonly Dictionary<Guid, string> keyOfTab = [];
    private string draftKey = string.Empty;
    private string sentFrom = string.Empty;
    private bool inputActive;

    // Der Text, wie ihn das Feld zuletzt hatte; weicht "input" ab, kam er von außen.
    private string fieldText = string.Empty;

    // Wohin der Cursor beim nächsten Fokussieren soll, in Zeichen.
    private int? caretTarget;
    private int caret;
    private double caretMovedAt;
    private float fieldWidth;
    private string input = string.Empty;
    private string? error;
    private (string Text, string Draft, Task<string?> Result)? pendingSend;
    private bool focusRequested;

    /// <summary>
    /// Platz, den der Bereich am unteren Fensterrand braucht. In einem kleinen Fenster weicht
    /// zuerst die Vorschau, dann wird die Fehlermeldung kürzer: Die Eingabe bleibt erreichbar.
    /// </summary>
    /// <param name="below">So viel Platz braucht das Fenster noch unter der Eingabe.</param>
    public float HeightFor(ChatTab tab, float below = 0)
    {
        var style = ImGui.GetStyle();
        var line = ImGui.GetTextLineHeight();
        var height = ImGui.GetFrameHeightWithSpacing()
            + (Theme.GameLook && !InWhisperWindow ? LabelGap + line - LabelOverlap : 0)
            + (chatSender.IsSendingFor(this) ? ImGui.GetFrameHeightWithSpacing() : 0);
        var room = ImGui.GetContentRegionAvail().Y - below - height - HistoryLines * line - 2 * style.WindowPadding.Y;

        errorHeight = Math.Min(FullErrorHeight(), Math.Max(line, room - style.ItemSpacing.Y));
        if (errorHeight > 0)
        {
            height += errorHeight + style.ItemSpacing.Y;
            room -= errorHeight + style.ItemSpacing.Y;
        }

        previewHeight = ShowsPreview(tab) ? MeasurePreview(tab, room - style.ItemSpacing.Y) : 0;
        return height + (previewHeight > 0 ? previewHeight + style.ItemSpacing.Y : 0);
    }

    // Spiel-Look: Abstand des Kanalnamens zum Verlauf und wie weit er auf der Kante des Felds sitzt.
    private static float LabelGap => 4 * ImGuiHelpers.GlobalScale;

    private static float LabelOverlap => 3 * ImGuiHelpers.GlobalScale;

    // Umbrochen wie beim Zeichnen: In einem schmalen Chat braucht die Meldung zwei Zeilen.
    private float FullErrorHeight() =>
        error is null ? 0 : ImGui.CalcTextSize(error, false, ImGui.GetContentRegionAvail().X).Y;

    /// <summary>
    /// So hoch wie der Text, höchstens 7 Zeilen und ein Drittel des Fensters; mehr scrollt.
    /// In einem kleinen Chat bleibt so genug Platz für den Verlauf.
    /// </summary>
    /// <param name="available">So viel ist überhaupt frei; reicht es nicht, entfällt sie (0).</param>
    private float MeasurePreview(ChatTab tab, float available)
    {
        var style = ImGui.GetStyle();
        var padding = PreviewPadding();
        var width = Math.Max(1f, ImGui.GetContentRegionAvail().X - 2 * padding.X - style.ScrollbarSize);
        var text = ShownDraft(tab);
        var font = ImGui.GetFont();
        if (cachedLines is not { } known || known.Text != text || known.Font != font || Math.Abs(known.Width - width) > 0.5f)
        {
            var runs = TextLayout.Wrap(
                HighlightSegmenter.Input(text, colors: tab.RpColors, quotes: ChatColors.QuotesEverywhere).Segments,
                width,
                part => ImGui.CalcTextSize(part).X);
            known = (text, width, font, runs.Count == 0 ? 1 : runs.Max(run => run.Line) + 1);
            cachedLines = known;
        }

        var line = ImGui.GetTextLineHeight();
        var room = (int)(ImGui.GetWindowHeight() / 3 / line);
        var shown = Math.Clamp(known.Lines, 1, Math.Clamp(room, 2, PreviewLines));
        var fitting = Math.Min(shown, (int)((available - 2 * padding.Y) / line));

        // Eine einzelne von mehreren Zeilen sagt nicht mehr als das Eingabefeld selbst.
        return fitting >= Math.Min(shown, 2) ? fitting * line + 2 * padding.Y : 0;
    }

    // Im Spiel-Look steht die Vorschau in einem Fenster in einer eigenen Fläche wie der Verlauf.
    private bool PreviewInPanel => Theme.GameLook && InWhisperWindow;

    private Vector2 PreviewPadding() =>
        PreviewInPanel ? new Vector2(8, 4) * ImGuiHelpers.GlobalScale : ImGui.GetStyle().WindowPadding;

    /// <summary>
    /// Der Entwurf, wie ihn die Vorschau zeigt. Beim Flüstern ohne den Befehl davor: An wen es
    /// geht, steht schon da, und verborgene Namen wären dort zu lesen.
    /// </summary>
    public string ShownDraft(ChatTab tab) =>
        SendChannels.IsTell(tab.SendCommand) ? input : SendChannels.Compose(input, tab.SendCommand);

    public void Focus() => focusRequested = true;

    /// <summary>Der Text, an dem gerade geschrieben wird.</summary>
    public string Draft
    {
        get => input;
        set => input = value;
    }

    /// <summary>Das Schreibfenster ist offen und zeigt den Text selbst.</summary>
    public bool HidePreview { get; set; }

    /// <summary>Die Vorschau über der Eingabe ist in den Einstellungen eingeschaltet.</summary>
    public bool ShowPreview { get; set; } = true;

    /// <summary>
    /// Steht in einem Fenster des Messengers: Der Knopf mit dem Kanal fehlt, an wen es geht,
    /// steht schon oben. Im Spiel-Look sieht das Feld aus wie in den Fenstern des Spiels.
    /// </summary>
    public bool InWhisperWindow { get; init; }

    /// <summary>Statt in die Zeile zu schreiben soll das Schreibfenster aufgehen.</summary>
    public bool UseWindow { get; set; }

    /// <summary>Der Neulings-Knopf rechts neben dem Feld.</summary>
    public NoviceButton Novice { get; set; }

    /// <summary>Wie Namen angezeigt werden, etwa als Deckname für Screenshots.</summary>
    public Func<string, string> DisplayName { get; set; } = name => name;

    /// <summary>Nach dem Senden gleich weiterschreiben können.</summary>
    public bool KeepFocus { get; set; }

    private bool windowRequested;

    /// <summary>Wahr, wenn seit der letzten Abfrage jemand zu schreiben begonnen hat.</summary>
    public bool TakeWindowRequest()
    {
        var requested = windowRequested;
        windowRequested = false;
        return requested;
    }

    public string? OlderEntry() => history.Older(input, draftKey);

    public string? NewerEntry() => history.Newer(draftKey);

    /// <summary>Wohin Text in diesem Tab geht, für Menschen.</summary>
    public string TargetLabel(ChatTab tab)
    {
        if (SendChannels.IsTell(tab.SendCommand))
            return L.WhisperHint(DisplayName(tab.Name));

        return ChannelLabel(tab);
    }

    /// <summary>Der Kanal des Tabs, ohne eigenen der des Spiels.</summary>
    private string ChannelLabel(ChatTab tab)
    {
        var label = tab.SendCommand.Length > 0
            ? SendChannels.LabelFor(tab.SendCommand)
            : SendChannels.WithDisplayName(chatSender.CurrentChannelLabel, chatSender.CurrentTellName, DisplayName);
        return label.Length > 0 ? label : L.Channel;
    }

    public string CounterFor(ChatTab tab)
    {
        var parts = SplitFor(tab).Parts.Count;
        var count = $"{input.Length}/{MessageSplitter.MaxInputChars}";
        return parts > 1 ? $"{count} ({L.MessageCount(parts)})" : count;
    }

    public void Insert(string text)
    {
        var combined = GamePlaceholders.Insert(input, text);

        // Verdrängter Entwurf bleibt mit Pfeil hoch erreichbar.
        if (!combined.Contains(input, StringComparison.Ordinal))
            history.Add(input, draftKey);

        input = combined;
        focusRequested = true;
    }

    /// <summary>Holt den Entwurf, der zum Tab gehört. Vor dem Zeichnen aufrufen.</summary>
    public void Select(ChatTab tab)
    {
        var key = KeyOf(tab);
        if (!keyOfTab.TryGetValue(tab.Id, out var previous) || previous != key)
        {
            // Wird die Welt erst später bekannt, ändert sich der Befehl: den Entwurf mitnehmen.
            if (previous is { Length: > 0 } && key.Length > 0)
                Rekey(previous, key);

            keyOfTab[tab.Id] = key;
            Adopt(key, tab);
        }

        if (key == draftKey)
            return;

        parkedDrafts[draftKey] = input;
        input = parkedDrafts.GetValueOrDefault(key, string.Empty);
        parkedDrafts.Remove(key);
        draftKey = key;
        error = null;
    }

    private static string KeyOf(ChatTab tab) =>
        SendChannels.IsTell(tab.SendCommand) ? tab.SendCommand : string.Empty;

    /// <summary>
    /// Ein Gespräch wechselt das Fenster: Der Entwurf zieht mit um, ebenso was von einem noch
    /// laufenden Versand zurückkommt.
    /// </summary>
    public void HandOver(ChatTab tab, ChatInputBar other)
    {
        HandleSendResult();
        var key = keyOfTab.GetValueOrDefault(tab.Id, KeyOf(tab));
        keyOfTab.Remove(tab.Id);
        other.keyOfTab[tab.Id] = key;
        Adopt(key, tab);
        other.Adopt(key, tab);

        var draft = DraftOf(key);
        SetDraft(key, string.Empty);
        if (other.DraftOf(key).Length == 0)
            other.SetDraft(key, draft);
        else
            history.Add(draft, key);

        if (sentFrom == key && chatSender.Reassign(this, other))
            other.sentFrom = key;

        if (pendingSend is { } pending && pending.Draft == key && other.pendingSend is null)
            (pendingSend, other.pendingSend) = (null, pending);

        if (key == draftKey)
            error = null;
    }

    /// <summary>
    /// Das Gespräch ist geschlossen. Sein Entwurf wartet weiter und geht auch dann an ein neues
    /// Gespräch mit der Person, wenn ihre Welt erst inzwischen bekannt wurde.
    /// </summary>
    public void Forget(ChatTab tab) => keyOfTab.Remove(tab.Id);

    /// <summary>Übernimmt, was aus einem früheren Gespräch mit derselben Person noch da ist.</summary>
    private void Adopt(string key, ChatTab tab)
    {
        if (key.Length == 0)
            return;

        // Zwei Personen auf verschiedenen Welten können gleich heißen: Was zu einem anderen offenen
        // Gespräch gehört oder nicht eindeutig ist, bleibt, wo es ist.
        var left = parkedDrafts.Keys.Append(draftKey).Append(sentFrom).Append(pendingSend?.Draft ?? string.Empty)
            .Where(other => other != key && SendChannels.IsSamePerson(other, key))
            .Where(other => !keyOfTab.Any(known => known.Key != tab.Id && known.Value == other))
            .Distinct()
            .ToList();
        if (left.Count == 1)
            Rekey(left[0], key);
    }

    private void Rekey(string from, string to)
    {
        history.Rename(from, to);

        // Liegt an beiden Stellen etwas, bleibt stehen, was man gerade sieht; das andere wartet
        // im Eingabeverlauf.
        var (keep, spare) = draftKey == from ? (DraftOf(from), DraftOf(to)) : (DraftOf(to), DraftOf(from));
        parkedDrafts.Remove(from);
        if (draftKey == from)
        {
            parkedDrafts.Remove(to);
            draftKey = to;
        }

        SetDraft(to, keep.Length > 0 ? keep : spare);
        if (keep.Length > 0 && spare.Length > 0)
            history.Add(spare, to);

        if (sentFrom == from)
            sentFrom = to;

        if (pendingSend is { } pending && pending.Draft == from)
            pendingSend = pending with { Draft = to };
    }

    /// <summary>Alle angefangenen Texte, samt dem Rest eines gerade abgebrochenen Versands.</summary>
    public Dictionary<string, string> KeepDrafts()
    {
        HandleSendResult();
        return parkedDrafts.Keys.Append(draftKey).Distinct()
            .Where(key => DraftOf(key).Length > 0)
            .ToDictionary(key => key, DraftOf);
    }

    /// <summary>Nach einem Update; was inzwischen getippt wurde, bleibt stehen.</summary>
    public void RestoreDrafts(IReadOnlyDictionary<string, string> drafts)
    {
        foreach (var (key, draft) in drafts)
        {
            if (DraftOf(key).Length == 0)
                SetDraft(key, draft);
        }
    }

    /// <summary>Beim Ausloggen: Ein anderer Charakter soll nichts davon sehen.</summary>
    public void Reset()
    {
        input = string.Empty;
        error = null;
        history.Clear();
        parkedDrafts.Clear();
        keyOfTab.Clear();
        draftKey = string.Empty;
        sentFrom = string.Empty;
        pendingSend = null;
        focusRequested = false;
        windowRequested = false;
    }

    /// <returns>true, wenn der Neulings-Knopf angeklickt wurde.</returns>
    public bool Draw(ChatTab tab)
    {
        HandleSendResult();

        if (previewHeight > 0 && ShowsPreview(tab))
            DrawPreview(tab);

        DrawProgress();
        DrawError();

        if (!InWhisperWindow)
            DrawChannelButton(tab);

        var split = SplitFor(tab);
        var counter = CounterFor(tab);

        // Der Zähler erscheint erst, wenn die Länge eine Rolle spielt oder sich etwas nicht
        // senden lässt; warum, steht in seinem Hinweis.
        var hasError = split.Error is not null && input.Length > 0;
        var showCounter = input.Length >= 200 || split.Parts.Count > 1 || hasError;

        if (!InWhisperWindow)
            ImGui.SameLine();

        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var side = ImGui.GetFrameHeight();
        var beside = showCounter ? ImGui.CalcTextSize(counter).X + spacing : 0;

        // Wird es neben dem Zähler eng, geht die Eingabe vor.
        var showNovice = Novice != NoviceButton.None
            && ImGui.GetContentRegionAvail().X - beside - side - spacing >= NarrowField * side;
        if (showNovice)
            beside += side + spacing;

        ImGui.SetNextItemWidth(beside > 0 ? -beside : -1f);

        var replaced = ReleaseOutdatedField(InputId, fieldText, input);
        focusRequested |= replaced;

        if (focusRequested && UseWindow)
        {
            focusRequested = false;
            windowRequested = true;
        }

        if (focusRequested && !IsEnterHeld())
        {
            ImGui.SetWindowFocus();
            ImGui.SetKeyboardFocusHere();
            focusRequested = false;

            // ImGui markiert beim Fokussieren alles; der nächste Tastendruck würde es überschreiben.
            caretTarget ??= int.MaxValue;
        }

        using (GameField())
        using (ImRaii.PushColor(ImGuiCol.FrameBg, Vector4.Zero, Theme.GameLook)
            .Push(ImGuiCol.FrameBgHovered, Vector4.Zero, Theme.GameLook)
            .Push(ImGuiCol.FrameBgActive, Vector4.Zero, Theme.GameLook))
        {
            // Ein Enter in genau diesem Bild galt noch dem alten Text.
            if (DrawHighlightedInput(tab) && !replaced)
                Submit(tab);
        }

        if (showCounter)
            DrawCounter(counter, hasError ? split.Error : null);

        if (!showNovice)
            return false;

        ImGui.SameLine();
        return ChatTabStrip.DrawNoviceButton(Novice, side);
    }

    /// <param name="problem">Warum sich der Text nicht senden lässt, sonst null.</param>
    private static void DrawCounter(string counter, string? problem)
    {
        ImGui.SameLine();
        if (problem is not null)
        {
            ImGui.TextColored(ChatColors.Error, counter);
            if (ImGui.IsItemHovered())
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextUnformatted(problem);
            }
        }
        else
        {
            ImGui.TextDisabled(counter);
        }
    }

    /// <summary>
    /// Ein aktives Feld behält seinen eigenen Text und überschriebe damit, was von außen
    /// dazukam, etwa den Rest einer abgelehnten Nachricht. Es wird deshalb kurz verlassen;
    /// danach muss der Aufrufer es wieder aktivieren.
    /// </summary>
    /// <param name="fieldText">Der Text, wie ihn das Feld zuletzt hatte.</param>
    public static bool ReleaseOutdatedField(string fieldId, string fieldText, string text)
    {
        if (fieldText == text || ImGuiP.GetActiveID() != ImGui.GetID(fieldId))
            return false;

        ImGuiP.ClearActiveID();
        return true;
    }

    /// <summary>
    /// Solange Enter noch gedrückt ist, bekommt kein Textfeld den Fokus: Die
    /// Tastenwiederholung würde den Entwurf sofort absenden.
    /// </summary>
    public static bool IsEnterHeld() => ImGui.IsKeyDown(ImGuiKey.Enter) || ImGui.IsKeyDown(ImGuiKey.KeypadEnter);

    public SplitResult SplitFor(ChatTab tab)
    {
        var text = SendChannels.Compose(input, tab.SendCommand);
        var mark = chatSender.Mark;
        if (cachedSplit is not { } cached || cached.Text != text || cached.Mark != mark)
        {
            cached = (text, mark, chatSender.Split(text));
            cachedSplit = cached;
        }

        return cached.Result;
    }

    /// <summary>Wo im Entwurf der zweite und jeder weitere Teil beginnt; leer, wenn alles in einen passt.</summary>
    public IReadOnlyList<int> SplitPointsFor(ChatTab tab)
    {
        var parts = SplitFor(tab).Parts;
        if (parts.Count < 2)
            return [];

        // Ohne eigenen Befehl steht der des Tabs vor dem Entwurf.
        var shift = SendChannels.Compose(input, tab.SendCommand).Length - input.Length;
        return [.. parts.Skip(1).Select(part => part.Start - shift).Where(point => point > 0 && point < input.Length)];
    }

    // Bei langem Text oder mehreren Teilen: Das einzeilige Feld zeigt nicht mehr alles.
    private bool ShowsPreview(ChatTab tab) =>
        ShowPreview && !HidePreview && input.Length > 0 && (overflows || SplitFor(tab).Parts.Count > 1);

    /// <summary>Der ganze Text umbrochen und gefärbt, als ein Block wie später im Verlauf.</summary>
    private void DrawPreview(ChatTab tab)
    {
        var min = ImGui.GetCursorScreenPos();
        if (PreviewInPanel)
            GameChrome.DrawPanel(ImGui.GetWindowDrawList(), min, min + new Vector2(ImGui.GetContentRegionAvail().X, previewHeight));

        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, PreviewPadding());
        using var child = ImRaii.Child(
            "##preview", new Vector2(0, previewHeight), true,
            PreviewInPanel ? ImGuiWindowFlags.AlwaysUseWindowPadding : ImGuiWindowFlags.None);
        if (!child.Success)
            return;

        var wasAtBottom = ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 1f;
        DrawColoredDraft(tab);

        // Beim Tippen am Ende bleiben, außer der Nutzer hat hochgescrollt.
        if (wasAtBottom)
            ImGui.SetScrollHereY(1f);
    }

    public void DrawColoredDraft(ChatTab tab)
    {
        var (isEmote, segments) = HighlightSegmenter.Input(
            ShownDraft(tab), colors: tab.RpColors, quotes: ChatColors.QuotesEverywhere);
        ChatMessageRenderer.DrawColored(
            segments,
            isEmote ? ChatColors.Emote : ChatColors.Speech,
            isEmote ? ChatColors.Speech : ChatColors.Emote);
    }

    /// <summary>In einem kleinen Fenster passt nicht jede Meldung ganz hinein, dann scrollt sie.</summary>
    private void DrawError()
    {
        // Kam sie erst in diesem Bild, ist noch kein Platz für sie eingeplant: Sie schöbe die
        // Eingabe kurz aus dem Fenster und steht deshalb ab dem nächsten da.
        if (error is null || errorHeight <= 0)
            return;

        using var color = ImRaii.PushColor(ImGuiCol.Text, ChatColors.Error);
        if (errorHeight >= FullErrorHeight())
        {
            Theme.Wrapped(error);
            return;
        }

        using var background = ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero);
        using var child = ImRaii.Child("##error", new Vector2(0, errorHeight));
        if (child.Success)
            Theme.Wrapped(error);
    }

    private void DrawProgress()
    {
        if (!chatSender.IsSendingFor(this))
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
        var isTell = SendChannels.IsTell(tab.SendCommand);
        var isFixed = tab.SendCommand.Length > 0;
        if (ChannelButton(tab, ChannelLabel(tab), isTell))
        {
            // Im Gespräch steht der Empfänger fest.
            if (isTell)
                focusRequested = true;
            else
                ImGui.OpenPopup("##channels");
        }

        if (isTell)
            return;

        using var spacing = Theme.PushMenuSpacing();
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
                chatSender.SendCommand(channel.Command, this);
            }

            focusRequested = true;
        }
    }

    /// <summary>
    /// Der Knopf zur Kanalwahl. Im Spiel-Look wie dort: der Kanal cremeweiß mit goldenem
    /// Schein auf der Oberkante des Felds und links daneben eine Sprechblase; beides öffnet
    /// die Auswahl.
    /// </summary>
    private bool ChannelButton(ChatTab tab, string label, bool isTell)
    {
        if (!Theme.GameLook)
            return ImGui.Button($"{label}###channel");

        var scale = ImGuiHelpers.GlobalScale;
        var side = ImGui.GetFrameHeight();
        var spacing = ImGui.GetStyle().ItemSpacing;
        var inset = 3 * scale;
        var text = isTell ? $"{label} ({DisplayName(tab.Name)})" : label;

        // Etwas eingerückt über dem Feld; die untere Kante der Schrift liegt auf seiner Oberkante.
        var start = ImGui.GetCursorPos();
        ImGui.SetCursorPos(new Vector2(start.X + side + spacing.X + 12 * scale - inset, start.Y + LabelGap));
        var height = Math.Max(1f, ImGui.GetTextLineHeight() - LabelOverlap - spacing.Y);
        var labelClicked = ImGui.InvisibleButton(
            "###channellabel", new Vector2(ImGui.CalcTextSize(text).X + 2 * inset, height));
        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        GameChrome.AddGlowText(ImGui.GetWindowDrawList(), min + new Vector2(inset, 0), text, hovered ? 1f : 0.92f);

        ImGui.SetCursorPosX(start.X);
        var bubbleClicked = ChatTabStrip.DrawIconButton(
            "###channel", FontAwesomeIcon.Comment, side, false, isTell ? null : L.Channel);
        return labelClicked || bubbleClicked;
    }

    /// <summary>
    /// Im Spiel-Look ist das Feld wie dort dunkel mit heller Oberkante und schräger Ecke.
    /// Gezeichnet wird es hier vorab, das Feld von ImGui bleibt durchsichtig. Wie es beim
    /// Tippen aussieht, richtet sich nach dem vorigen Bild.
    /// </summary>
    private IDisposable? GameField()
    {
        if (!Theme.GameLook)
            return null;

        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcItemWidth(), ImGui.GetFrameHeight());
        if (InWhisperWindow)
            GameChrome.DrawWindowField(ImGui.GetWindowDrawList(), min, min + size, inputActive);
        else
            GameChrome.DrawField(ImGui.GetWindowDrawList(), min, min + size, inputActive);

        return ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, 3 * ImGuiHelpers.GlobalScale)
            .Push(ImGuiStyleVar.FrameBorderSize, 0f)
            .Push(ImGuiStyleVar.FramePadding, new Vector2(8 * ImGuiHelpers.GlobalScale, ImGui.GetStyle().FramePadding.Y));
    }

    /// <summary>
    /// Eingabefeld, das schon beim Tippen färbt. ImGui liefert Auswahl und Tastatur,
    /// den Text zeichnet <see cref="InputTextPainter"/>.
    /// </summary>
    /// <returns>true, wenn die Eingabe mit Enter abgeschlossen wurde.</returns>
    private bool DrawHighlightedInput(ChatTab tab)
    {
        var emoteByDefault = SendChannels.IsEmote(tab.SendCommand);
        var before = input;

        // Unsichtbar: Den Text zeichnen wir selbst, siehe InputTextPainter.
        using (ImRaii.PushColor(ImGuiCol.Text, Vector4.Zero))
        {
            using var paste = PasteSource.For(inputActive);
            suggestionKeys.Take(inputActive);

            // Ohne EnterReturnsTrue, damit "input" bei jedem Tastendruck aktuell ist.
            ImGui.InputTextWithHint(
                InputId,
                SendChannels.IsTell(tab.SendCommand) ? L.WhisperHint(DisplayName(tab.Name)) : L.InputHint,
                ref input,
                InputBufferSize,
                ImGuiInputTextFlags.CallbackHistory | ImGuiInputTextFlags.CallbackAlways
                    | ImGuiInputTextFlags.CallbackCompletion,
                (ImGuiInputTextCallbackDataPtr data) => FieldCallback.Run(data, OnInputEvent));

            suggestionKeys.GiveBack();
        }

        var wasActive = inputActive;
        inputActive = ImGui.IsItemActive();

        // Escape verwirft sonst alles seit dem Anklicken; es soll nur das Feld verlassen.
        if (ImGui.IsItemDeactivated() && ImGui.IsKeyPressed(ImGuiKey.Escape))
            input = before;

        // Vielleicht mitten in der Eingabe eines Emojis. Nur jetzt: Sonst gehört der Entwurf
        // womöglich gerade dem Schreibfenster.
        if (ImGui.IsItemDeactivated())
            input = StrayCharacters.Clean(input);

        fieldText = input;

        // Auch ein Klick in die Zeile öffnet das Schreibfenster.
        if (UseWindow && ImGui.IsItemActivated())
            windowRequested = true;

        var submitted = ImGui.IsItemDeactivated()
            && (ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false));

        overflows = ImGui.CalcTextSize(input).X
            > ImGui.GetItemRectSize().X - ImGui.GetStyle().FramePadding.X * 2;

        DrawText(emoteByDefault, tab.RpColors);
        DrawSuggestions(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), wasActive);
        return submitted;
    }

    private void DrawSuggestions(Vector2 min, Vector2 max, bool wasActive)
    {
        if (inputActive)
        {
            keepSuggestions = 0;
            completion.Update(input, caret);
        }
        else if (!wasActive && --keepSuggestions < 0)
        {
            keepSuggestions = 0;
            completion.Close();
            return;
        }

        // Ein Klick in die Liste nimmt dem Feld den Fokus, deshalb zählt auch das Bild danach.
        var picked = SuggestionList.Draw(completion, min, max, above: true);
        if (picked < 0)
            return;

        // Ohne Änderung hat der Klick eine Kategorie geöffnet; dort geht es weiter.
        var edit = completion.Pick(input, picked);
        input = edit?.ApplyTo(input) ?? input;
        caretTarget = edit?.CaretAfter ?? caret;
        keepSuggestions = completion.ChoosesPhrase ? SuggestionList.FramesToRefocus : 0;
        focusRequested = true;
    }

    /// <summary>
    /// Pfeil hoch/runter blättert durch Gesendetes; nach dem Fokussieren geht der Cursor ans Ende.
    /// </summary>
    private void OnInputEvent(ImGuiInputTextCallbackDataPtr data)
    {
        if (data.EventFlag != ImGuiInputTextFlags.CallbackHistory)
        {
            SuggestionList.OnInputEvent(completion, data);
            PlaceCaret(data, ref caretTarget);

            var position = Encoding.UTF8.GetCharCount(data.BufTextSpan[..data.CursorPos]);
            if (position != caret)
            {
                caret = position;
                caretMovedAt = ImGui.GetTime();
            }

            return;
        }

        var entry = data.EventKey switch
        {
            ImGuiKey.UpArrow => OlderEntry(),
            ImGuiKey.DownArrow => NewerEntry(),
            _ => null,
        };

        if (entry is not null)
        {
            data.DeleteChars(0, data.BufTextLen);
            data.InsertChars(0, entry);
        }
    }

    /// <summary>Setzt den Cursor einmalig an die gewünschte Stelle, spätestens ans Ende.</summary>
    public static void PlaceCaret(ImGuiInputTextCallbackDataPtr data, ref int? target)
    {
        if (target is not { } wanted)
            return;

        target = null;
        var text = Encoding.UTF8.GetString(data.BufTextSpan);
        SuggestionList.SetCaret(data, Encoding.UTF8.GetByteCount(text.AsSpan(0, Math.Min(wanted, text.Length))));
    }

    /// <summary>Zeichnet Text und Cursor über das unsichtbare Feld.</summary>
    private void DrawText(bool emoteByDefault, bool rpColors)
    {
        var frameMin = ImGui.GetItemRectMin();
        var frameMax = ImGui.GetItemRectMax();
        var textOrigin = frameMin + ImGui.GetStyle().FramePadding;
        var active = ImGui.IsItemActive();

        // Langer Text ist nur bei aktivem Feld seitlich verschoben.
        if (active)
        {
            var state = ImGuiP.GetInputTextState(ImGuiP.GetItemID());
            if (!state.IsNull)
            {
                textOrigin.X -= state.ScrollX;

                // Erscheint der Zähler, wird das Feld schmaler. Den Cursor holt ImGui sonst erst beim
                // nächsten Tastendruck wieder ins Bild.
                state.CursorFollow |= frameMax.X - frameMin.X != fieldWidth;
            }
        }

        fieldWidth = frameMax.X - frameMin.X;

        var (isEmote, segments) = HighlightSegmenter.Input(
            input, emoteByDefault, rpColors, ChatColors.QuotesEverywhere);
        var normal = ImGui.GetColorU32(isEmote ? ChatColors.Emote : ChatColors.Speech);
        var highlighted = ImGui.GetColorU32(isEmote ? ChatColors.Speech : ChatColors.Emote);

        InputTextPainter.DrawLine(textOrigin, input, 0, segments, normal, highlighted, frameMin, frameMax);
        spellMarks.DrawLine(
            textOrigin, input, 0, spellMarks.Find(input, active ? caret : null, caretMovedAt), active, frameMin, frameMax);

        if (active)
        {
            var draw = ImGui.GetWindowDrawList();
            draw.PushClipRect(frameMin, frameMax, true);
            InputTextPainter.DrawCaret(textOrigin, input, caret, normal, caretMovedAt);
            draw.PopClipRect();
        }
    }

    /// <returns>true, wenn etwas gesendet wurde.</returns>
    public bool Submit(ChatTab tab)
    {
        // Das Ergebnis davor auch dann abholen, wenn das Chatfenster nicht gezeichnet wurde.
        HandleSendResult();

        // Enter bei leerem Feld verlässt nur die Eingabe, wie im Spiel.
        if (string.IsNullOrWhiteSpace(input) || pendingSend is not null)
            return false;

        error = null;
        var message = SendChannels.Compose(input, tab.SendCommand);

        // Geflüstertes ohne den Befehl davor: Es bleibt ohnehin im Verlauf dieses Gesprächs, und
        // der Name stünde sonst beim Zurückblättern da, auch wenn Namen verborgen sind.
        history.Add(input, draftKey);

        // Läuft noch ein Versand, wird dieser hier abgelehnt; ein Abbruch gehört dann zum alten.
        if (!chatSender.IsSendingFor(this))
            sentFrom = draftKey;

        pendingSend = (input, draftKey, chatSender.SendAsync(message, this));
        input = string.Empty;

        // Erst nach dem Loslassen von Enter, siehe IsEnterHeld.
        if (KeepFocus)
            focusRequested = true;

        return true;
    }

    private void HandleSendResult()
    {
        if (chatSender.TakeAbort(this) is { } abort)
        {
            error = abort.Reason;

            // Beim Flüstern ohne den Befehl davor: An wen es geht, steht schon da, und der Name
            // wäre sonst auch bei verborgenen Namen zu lesen.
            var unsent = SendChannels.WithoutCommand(abort.Unsent, sentFrom);

            // Den Rest zurückgeben, aber nichts überschreiben, was inzwischen getippt wurde:
            // Dann wartet er im Eingabeverlauf.
            if (DraftOf(sentFrom).Length == 0)
            {
                SetDraft(sentFrom, unsent);
            }
            else if (unsent.Length > 0)
            {
                history.Add(unsent, sentFrom);
                error = $"{abort.Reason} {L.UnsentInHistory}";
            }
        }

        // Ein Befehl aus einem Menü in diesem Fenster konnte nicht raus.
        if (chatSender.TakeNotice(this) is { } notice)
            error = notice;

        if (pendingSend is not { Result.IsCompleted: true } pending)
            return;

        pendingSend = null;

        var result = pending.Result.IsCompletedSuccessfully
            ? pending.Result.Result
            : L.SendFailed;
        if (result is null)
            return;

        // Abgelehnten Text zurückgeben, damit er nicht verloren geht. Wurde schon Neues
        // getippt, liegt er im Eingabeverlauf (seit dem Absenden).
        error = result;
        if (DraftOf(pending.Draft).Length == 0)
            SetDraft(pending.Draft, pending.Text);
        else
            error = $"{result} {L.UnsentInHistory}";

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
