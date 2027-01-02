using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Was auf den Seiten der Einstellungen steht; wie es aussieht, regelt <see cref="SettingsUi"/>.</summary>
public sealed class SettingsPages(
    Configuration configuration,
    Action save,
    ChatArchive archive,
    CharacterSettingsStore characterSettings,
    SettingsFonts fonts,
    ChatRangeControls range)
{
    // Von wem die Einstellungen kommen sollen und wann sie zuletzt übernommen wurden.
    private ulong chosenCharacter;
    private long takenOverAt = long.MinValue / 2;

    /// <summary>Öffnet die Ersteinrichtung; setzt das Plugin.</summary>
    public Action OpenSetup { get; set; } = () => { };

    /// <summary>Zur Auswahl der Schrift.</summary>
    public Action OpenFonts { get; set; } = () => { };

    /// <summary>Verhalten des Chatfensters.</summary>
    public void DrawChat(SettingsUi ui)
    {
        using (ui.BeginCard(FontAwesomeIcon.WindowMaximize, L.WindowHeading))
        {
            ui.Toggle(L.LockWindow, configuration.LockWindow, v => configuration.LockWindow = v, L.LockWindowHint);
            ui.Toggle(
                L.ShowNoviceButton, configuration.ShowNoviceButton, v => configuration.ShowNoviceButton = v,
                L.ShowNoviceButtonHint);
        }

        using (ui.BeginCard(FontAwesomeIcon.Keyboard, L.KeyboardHeading))
        {
            ui.Keys(L.NextTab, L.NextTabHint, L.KeyControl, "Tab");
            ui.Keys(L.PreviousTab, L.PreviousTabHint, L.KeyControl, L.KeyShift, "Tab");
        }
    }

    public void DrawWriting(SettingsUi ui)
    {
        using (ui.BeginCard(FontAwesomeIcon.PenNib, L.InputHeading))
        {
            ui.Toggle(
                L.UseWritingWindow, configuration.UseWritingWindow, v => configuration.UseWritingWindow = v,
                L.UseWritingWindowHint);
            using (var more = ui.BeginReveal("preview", !configuration.UseWritingWindow))
            {
                if (more.Visible)
                {
                    ui.Toggle(
                        L.ShowInputPreview, configuration.ShowInputPreview, v => configuration.ShowInputPreview = v,
                        L.ShowInputPreviewHint);
                }
            }

            ui.Toggle(L.KeepInputFocus, configuration.KeepInputFocus, v => configuration.KeepInputFocus = v);
        }

        using (ui.BeginCard(FontAwesomeIcon.Magic, L.AssistHeading))
        {
            ui.Toggle(L.ShowCommandHelp, configuration.ShowCommandHelp, v => configuration.ShowCommandHelp = v);
            ui.Keys(L.TranslateLabel, L.TranslateHint, "Tab");
        }

        DrawLongMessages(ui);
    }

    /// <summary>Wie lange Nachrichten für Leser ohne Plugin aussehen.</summary>
    private void DrawLongMessages(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.AlignLeft, L.LongMessagesHeading);

        var marks = Enum.GetValues<ContinuationMark>();
        if (ui.Shows(L.ContinuationMarkLabel, L.ContinuationMarkHint))
        {
            ui.Label(L.ContinuationMarkLabel, L.ContinuationMarkHint);
            var clicked = ui.Chips(
                "mark", [.. marks.Select(mark => new Chip(L.MarkName(mark), mark == configuration.ContinuationMark))]);
            if (clicked >= 0)
            {
                configuration.ContinuationMark = marks[clicked];
                save();
            }
        }

        var pause = (float)PartPacing.PauseOf(configuration.PartPauseSeconds).TotalSeconds;
        if (ui.Slider(L.PartPause, ref pause, PartPacing.Shortest, PartPacing.Longest, "%.1f s", L.PartPauseHint))
            configuration.PartPauseSeconds = pause;

        ui.Note(L.SplitPointsHint);
    }

    /// <summary>Geflüstertes in eigenen Fenstern statt im Chat.</summary>
    public void DrawMessenger(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Comments, L.MessengerTitle);
        ui.Toggle(L.UseMessenger, configuration.Messenger, v => configuration.Messenger = v, L.UseMessengerHint);

        using var more = ui.BeginReveal("messenger", configuration.Messenger);
        if (!more.Visible)
            return;

        ui.Toggle(
            L.MessengerWaits, configuration.MessengerWaitsInCombat, v => configuration.MessengerWaitsInCombat = v,
            L.MessengerWaitsHint);
        ui.Note(L.MessengerNote);
    }

    public void DrawMentions(SettingsUi ui)
    {
        using (ui.BeginCard(FontAwesomeIcon.At, L.OwnNameHeading))
        {
            ui.Toggle(
                L.HighlightMentions, configuration.HighlightMentions, v => configuration.HighlightMentions = v,
                L.HighlightMentionsHint);
            ui.TextField(
                L.MentionWords, configuration.MentionWords, 200, v => configuration.MentionWords = v, L.MentionWordsHint);
        }

        using (ui.BeginCard(FontAwesomeIcon.VolumeUp, L.SoundHeading))
        {
            if (!ui.Shows(L.NotificationSound, L.SoundHint))
                return;

            ui.Label(L.NotificationSound, L.SoundHint);
            var clicked = ui.Chips(
                "sound",
                [
                    .. Enumerable.Range(0, GameSound.Count + 1).Select(
                        sound => new Chip(sound == 0 ? L.SoundOff : $"{sound}", sound == configuration.NotificationSound)),
                ]);
            if (clicked < 0)
                return;

            configuration.NotificationSound = clicked;
            save();
            GameSound.Play(clicked);
        }
    }

    public void DrawRange(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.StreetView, L.RangeHeading);

        var yalms = ChatRange.Clamp(configuration.ChatRangeYalms);
        if (!ui.Searching && ui.Shows())
            RangeView.Draw(ui, configuration.LimitChatRange ? yalms : null);

        // Was man hier einstellt, zeigt auch der Kreis im Spiel.
        if (ui.Toggle(L.LimitChatRange, configuration.LimitChatRange, v => configuration.LimitChatRange = v))
            range.ShowCircle();

        using (var more = ui.BeginReveal("range", configuration.LimitChatRange))
        {
            if (more.Visible)
            {
                if (ui.Slider(
                        L.ChatRangeSlider, ref yalms, ChatRange.Smallest, ChatRange.Largest, L.RangeFormat,
                        touched: range.ShowCircle))
                {
                    configuration.ChatRangeYalms = yalms;
                }

                if (ui.Toggle(L.ShowRangeCircle, configuration.ShowRangeCircle, v => configuration.ShowRangeCircle = v))
                    range.ShowCircle();
            }
        }

        ui.Note(L.LimitChatRangeHint, FontAwesomeIcon.InfoCircle);
    }

    public void DrawStyle(SettingsUi ui)
    {
        using (ui.BeginCard(FontAwesomeIcon.Palette, L.StyleHeading))
        {
            DrawLook(ui);
            DrawOpacity(ui);
        }

        using (ui.BeginCard(FontAwesomeIcon.Font, L.ChatFontLabel))
        {
            var chosen = configuration.ChosenFont();
            if (ui.Shows(FontPicker.Names, L.FontHint(chosen)))
            {
                if (FontPicker.Draw(ui, fonts, chosen) is { } font && font != chosen)
                {
                    configuration.Font = font;
                    save();
                }

                ui.Note(L.FontHint(chosen), FontAwesomeIcon.InfoCircle);
            }

            ui.Note(L.FontSizeHint);
        }
    }

    private void DrawLook(SettingsUi ui)
    {
        DrawLookPicker(ui);
        using var more = ui.BeginReveal("game", configuration.GameLook);
        if (more.Visible)
            ui.Note(L.GameLookHint);
    }

    /// <summary>Nur die Auswahl des Stils.</summary>
    public void DrawLookPicker(SettingsUi ui)
    {
        var look = configuration.ChatLook();
        if (ui.Shows([.. Enum.GetValues<Look>().SelectMany(l => new[] { L.LookName(l), L.LookHint(l) })])
            && LookPicker.Draw(ui, look) is { } chosen && chosen != look)
        {
            configuration.GameLook = chosen == Look.Game;
            configuration.CompactLook = chosen == Look.Compact;
            save();
        }
    }

    private void DrawOpacity(SettingsUi ui)
    {
        // Der Spiel-Look hat einen eigenen Wert: Dort reicht der Regler bis ganz schwarz.
        var game = configuration.GameLook;
        var opacity = (game ? configuration.GameBackgroundOpacity() : configuration.WindowOpacity) * 100f;
        if (!ui.Slider(L.Opacity, ref opacity, 0f, 100f, "%.0f %%", game ? L.GameOpacityHint : null))
            return;

        if (game)
            configuration.GameOpacity = opacity / 100f;
        else
            configuration.WindowOpacity = opacity / 100f;
    }

    public void DrawMessages(SettingsUi ui)
    {
        using (ui.BeginCard(FontAwesomeIcon.Stream, L.LineHeading))
        {
            ui.Toggle(L.ShowTimestamps, configuration.ShowTimestamps, v => configuration.ShowTimestamps = v);
            ui.Toggle(L.ShowWorldNames, configuration.ShowWorldNames, v => configuration.ShowWorldNames = v);
        }

        using (ui.BeginCard(FontAwesomeIcon.EyeSlash, L.HideHeading))
        {
            ui.Toggle(L.HideNames, configuration.HideNames, v => configuration.HideNames = v, L.HideNamesHint);
            ui.Toggle(L.HideGilAdverts, configuration.HideGilAdverts, v => configuration.HideGilAdverts = v);
            DrawHiddenMarkers(ui);
        }
    }

    private void DrawHiddenMarkers(SettingsUi ui)
    {
        if (!ui.Shows(L.HideRpMarkers, L.HideRpMarkersHint))
            return;

        ui.Label(L.HideRpMarkers, L.HideRpMarkersHint);
        var marks = HighlightSegmenter.AllMarks.ToList();
        var clicked = ui.Chips(
            "markers",
            [
                .. marks.Select(mark => new Chip(
                    L.ColorName(ChatPalette.ForMark(mark)!.Value), configuration.HiddenMarkers.Contains(mark),
                    ChatColors.Get(ChatPalette.ForMark(mark)!.Value))),
            ]);
        if (clicked < 0)
            return;

        if (!configuration.HiddenMarkers.Remove(marks[clicked]))
            configuration.HiddenMarkers.Add(marks[clicked]);
        save();
    }

    public void DrawGeneral(SettingsUi ui)
    {
        DrawLanguage(ui);
        DrawDyslexia(ui);

        using (ui.BeginCard(FontAwesomeIcon.History, L.HistoryHeading))
        {
            // Schon ein kurzer kleiner Wert beim Ziehen würfe sonst ältere Nachrichten weg.
            ui.SliderOnRelease(
                L.MessagesInMemory, configuration.MaxChatMessages, 100, 2000, "%d",
                v => configuration.MaxChatMessages = v);

            ui.Toggle(L.SaveHistory, configuration.SaveHistory, v => configuration.SaveHistory = v, L.SaveHistoryHint);
            if (ui.Shows(L.OpenFolder))
            {
                ui.PlaceButton();
                if (ui.Button(L.OpenFolder, FontAwesomeIcon.FolderOpen))
                    archive.OpenFolder();
                ui.AfterButton();
            }
        }

        DrawCharacters(ui);

        using (ui.BeginCard(FontAwesomeIcon.Magic, L.SetupHeading))
        {
            if (ui.Shows(L.SetupAgain, L.SetupAgainHint) && ui.Link(L.SetupAgain, L.SetupAgainHint))
                OpenSetup();
        }
    }

    /// <summary>Gleich unter der Sprache, weil es ihn nur auf Deutsch gibt.</summary>
    private void DrawDyslexia(SettingsUi ui)
    {
        if (L.Current != UiLanguage.German)
            return;

        using var card = ui.BeginCard(FontAwesomeIcon.BookReader, L.DyslexiaHeading);
        ui.Toggle(L.DyslexiaMode, configuration.DyslexiaMode, v => configuration.DyslexiaMode = v, L.DyslexiaModeHint);

        using var more = ui.BeginReveal("dyslexia", configuration.DyslexiaMode);
        if (!more.Visible)
            return;

        ui.Toggle(L.SpellingHelp, configuration.SpellingHelp, v => configuration.SpellingHelp = v, L.SpellingHelpHint);
        ui.Toggle(L.EasyReading, configuration.EasyReading, v => configuration.EasyReading = v, L.EasyReadingHint);
        var font = L.DyslexiaFontHint(configuration.ChosenFont());
        if (ui.Shows(L.ChatFontLabel, font) && ui.Link(L.ChatFontLabel, font))
            OpenFonts();

        using var words = ui.BeginReveal("words", configuration.SpellingHelp);
        if (words.Visible)
            ui.TextField(L.OwnWords, configuration.OwnWords, 20_000, v => configuration.OwnWords = v, L.OwnWordsHint);
    }

    public void DrawLanguage(SettingsUi ui)
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Globe, L.LanguageHeading);
        var languages = Enum.GetValues<UiLanguage>();
        if (!ui.Shows([.. languages.Select(Name)]))
            return;

        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vector2(0, ImGui.GetTextLineHeight() / 3));
        var clicked = ui.Chips(
            "language", [.. languages.Select(language => new Chip(Name(language), language == configuration.Language))]);
        if (clicked < 0)
            return;

        configuration.Language = languages[clicked];
        save();

        // Sprachnamen stehen in ihrer eigenen Sprache, damit man sie immer findet.
        static string Name(UiLanguage language) => language switch
        {
            UiLanguage.German => "Deutsch",
            UiLanguage.English => "English",
            UiLanguage.French => "Français",
            UiLanguage.Japanese => "日本語",
            _ => L.LanguageAutomatic,
        };
    }

    /// <summary>Jeder Charakter hat eigene Einstellungen; hier übernimmt man die eines anderen.</summary>
    private void DrawCharacters(SettingsUi ui)
    {
        var others = characterSettings.Others;
        if (others.Count == 0)
            return;

        using var card = ui.BeginCard(FontAwesomeIcon.UserFriends, L.CharactersHeading);
        var named = others.Where(character => character.Name.Length > 0).ToList();
        if (named.Count > 0)
            DrawTakeOver(ui, named);

        if (named.Count < others.Count)
            ui.Note(L.CharactersWithoutName(others.Count - named.Count), FontAwesomeIcon.InfoCircle);
    }

    private void DrawTakeOver(SettingsUi ui, List<CharacterSettings> characters)
    {
        // Gibt es nur einen, muss man ihn nicht erst wählen.
        var chosen = characters.Find(character => character.ContentId == chosenCharacter)
            ?? (characters.Count == 1 ? characters[0] : null);
        var visible = ui.Combo(
            L.TakeOverFrom,
            chosen is null ? L.ChooseCharacter : Name(chosen),
            characters.Select(character => (
                $"{Name(character)}##{character.ContentId}",
                character == chosen,
                (Action)(() => chosenCharacter = character.ContentId))),
            L.TakeOverFromHint);
        if (!visible)
            return;

        ui.PlaceButton();

        // Strg verhindert, dass ein Fehlklick die eigenen Einstellungen überschreibt.
        if (ui.Button(L.TakeOver, FontAwesomeIcon.Copy, enabled: chosen is not null && ImGui.GetIO().KeyCtrl))
        {
            characterSettings.TakeOver(chosen!);
            takenOverAt = Environment.TickCount64;
        }

        var place = ImGui.GetItemRectMax();
        var done = ui.Motion.To(ImGui.GetID("takenover"), Environment.TickCount64 - takenOverAt < 4000);
        if (done > 0.01f)
        {
            var middle = (ImGui.GetItemRectMin().Y + place.Y) / 2;
            var left = place.X + 16 * ImGuiHelpers.GlobalScale;
            SettingsUi.Icon(new Vector2(left, middle), FontAwesomeIcon.Check, Theme.Gold with { W = done });
            SettingsUi.Text(
                new Vector2(left + ImGui.GetTextLineHeight() * 0.8f, middle - ImGui.GetTextLineHeight() / 2),
                Theme.Gold with { W = done }, L.TakenOver);
        }

        ui.AfterButton();

        static string Name(CharacterSettings character) =>
            character.World.Length > 0 ? $"{character.Name} ({character.World})" : character.Name;
    }
}
