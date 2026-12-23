using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Das Einstellungsfenster: Banner, Seitenleiste und die einzelnen Seiten.</summary>
public sealed class SettingsWindow : ThemedWindow
{
    public enum Page
    {
        General,
        Display,
        Tabs,
        Changes,
        About,
    }

    private static readonly (Page Page, FontAwesomeIcon Icon, Func<string> Label)[] Pages =
    [
        (Page.General, FontAwesomeIcon.SlidersH, () => L.PageGeneral),
        (Page.Display, FontAwesomeIcon.Palette, () => L.PageDisplay),
        (Page.Tabs, FontAwesomeIcon.Comments, () => L.PageTabs),
        (Page.Changes, FontAwesomeIcon.ClipboardList, () => L.PageChanges),
        (Page.About, FontAwesomeIcon.InfoCircle, () => L.PageAbout),
    ];

    // Erst die breiten, dann die schmalen, dann die mit Serifen.
    private static readonly ChatFont[] ChatFontOrder =
    [
        ChatFont.NotoSans,
        ChatFont.AtkinsonHyperlegible,
        ChatFont.OpenSans,
        ChatFont.FiraSans,
        ChatFont.RobotoCondensed,
        ChatFont.ArialNarrow,
        ChatFont.Gelasio,
        ChatFont.Dalamud,
    ];

    private readonly Configuration configuration;
    private readonly Action saveConfiguration;
    private readonly ChatArchive archive;
    private readonly ITextureProvider textures;
    private readonly string imageDirectory;
    private readonly TabsPage tabsPage;
    private readonly ChatFonts fonts;
    private readonly CharacterSettingsStore characterSettings;
    private readonly Func<string?> characterName;
    private readonly ChatRangeControls range;
    private long copiedAt = long.MinValue / 2;
    private readonly AnimatedBanner banner;

    private Page current = Page.General;

    public SettingsWindow(
        Configuration configuration,
        Action saveConfiguration,
        ITextureProvider textures,
        string imageDirectory,
        ChatArchive archive,
        CharacterSettingsStore characterSettings,
        ChatFonts fonts,
        Func<string?> characterName,
        ChatRangeControls range)
        : base("RP Companion###RpCompanionSettings")
    {
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.archive = archive;
        this.textures = textures;
        this.imageDirectory = imageDirectory;
        this.fonts = fonts;
        tabsPage = new TabsPage(configuration, saveConfiguration, fonts);
        this.characterSettings = characterSettings;
        this.characterName = characterName;
        this.range = range;
        banner = new AnimatedBanner(textures, imageDirectory);

        Size = new Vector2(760, 600);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(640, 440),
            // Breiter als der Banner soll das Fenster nicht werden.
            MaximumSize = new Vector2(AnimatedBanner.Width, float.MaxValue),
        };

        // Ohne Titelleiste: Der Banner ist der Kopf des Fensters und dient auch zum Verschieben.
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    }

    public override void PreDraw()
    {
        base.PreDraw();

        // Kein Innenabstand, damit der Banner bis an den Rand reicht.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar();
        base.PostDraw();
    }

    public void Open(Page page)
    {
        current = page;
        IsOpen = true;
        BringToFront();
    }

    /// <summary>Öffnet die Tab-Seite mit diesem Tab.</summary>
    public void OpenTab(Guid tabId)
    {
        tabsPage.Select(tabId);
        Open(Page.Tabs);
    }

    public void AddTab(ChatTab tab)
    {
        tabsPage.Add(tab);
        Open(Page.Tabs);
    }

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var margin = 9 * scale;

        // Die Bereiche unter dem Banner bekommen wieder ihren normalen Innenabstand.
        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(margin, margin));

        var width = ImGui.GetWindowWidth();
        var bannerBottom = width * AnimatedBanner.Height / AnimatedBanner.Width;
        banner.Draw(width);
        DrawCloseButton(width);

        ImGui.SetCursorPos(new Vector2(margin, bannerBottom));
        var height = ImGui.GetWindowHeight() - bannerBottom - margin;

        using (var sidebar = ImRaii.Child("##sidebar", new Vector2(150 * scale, height), true))
        {
            if (sidebar.Success)
                DrawSidebar();
        }

        ImGui.SameLine(0, margin);

        var contentWidth = width - ImGui.GetCursorPosX() - margin;
        using var content = ImRaii.Child($"##page{current}", new Vector2(contentWidth, height), true);
        if (!content.Success)
            return;

        switch (current)
        {
            case Page.General:
                DrawGeneral();
                break;
            case Page.Display:
                DrawDisplay();
                break;
            case Page.Tabs:
                tabsPage.Draw();
                break;
            case Page.Changes:
                DrawChanges();
                break;
            case Page.About:
                DrawAbout();
                break;
        }
    }

    /// <summary>Runder Schließen-Knopf oben rechts auf dem Banner.</summary>
    private void DrawCloseButton(float windowWidth)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = 24 * scale;

        ImGui.SetCursorPos(new Vector2(windowWidth - side - 8 * scale, 8 * scale));
        if (ImGui.InvisibleButton("##close", new Vector2(side, side)))
            IsOpen = false;

        var hovered = ImGui.IsItemHovered();
        var min = ImGui.GetItemRectMin();
        var draw = ImGui.GetWindowDrawList();

        draw.AddCircleFilled(
            min + new Vector2(side, side) / 2,
            side / 2,
            ImGui.GetColorU32(hovered ? Theme.Accent : new Vector4(0f, 0f, 0f, 0.45f)));

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = FontAwesomeIcon.Times.ToIconString();
            var position = min + (new Vector2(side, side) - ImGui.CalcTextSize(icon)) / 2;
            draw.AddText(position, ImGui.GetColorU32(hovered ? Vector4.One : Theme.Gold), icon);
        }
    }

    private void DrawSidebar()
    {
        var iconWidth = 26 * ImGuiHelpers.GlobalScale;
        var rowHeight = ImGui.GetFrameHeight();

        foreach (var (page, icon, label) in Pages)
        {
            var start = ImGui.GetCursorPos();
            if (ImGui.Selectable($"##{page}", page == current, ImGuiSelectableFlags.None, new Vector2(0, rowHeight)))
                current = page;

            var next = ImGui.GetCursorPos();
            var textY = start.Y + (rowHeight - ImGui.GetTextLineHeight()) / 2;

            ImGui.SetCursorPos(new Vector2(start.X + 4, textY));
            using (ImRaii.PushFont(UiBuilder.IconFont))
                ImGui.TextColored(page == current ? Theme.Gold : Theme.Muted, icon.ToIconString());

            ImGui.SetCursorPos(new Vector2(start.X + 4 + iconWidth, textY));
            ImGui.TextUnformatted(label());
            ImGui.SetCursorPos(next);
        }

        // Jeder Charakter hat seine eigenen Einstellungen; hier sieht man, wessen man ändert.
        if (characterName() is { Length: > 0 } name)
        {
            var lineHeight = ImGui.GetTextLineHeightWithSpacing();
            ImGui.SetCursorPosY(Math.Max(
                ImGui.GetCursorPosY(), ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - 2 * lineHeight));
            ImGui.TextColored(Theme.Muted, L.SettingsFor);
            using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.Gold);
            ImGui.TextUnformatted(name);
        }
    }

    private void DrawGeneral()
    {
        Theme.Heading(L.ChatWindowHeading);

        Toggle(L.HideNativeChat, configuration.ReplaceNativeChat, v => configuration.ReplaceNativeChat = v);
        Toggle(L.HideGilAdverts, configuration.HideGilAdverts, v => configuration.HideGilAdverts = v);
        Toggle(L.UseWritingWindow, configuration.UseWritingWindow, v => configuration.UseWritingWindow = v);
        Toggle(L.ShowInputPreview, configuration.ShowInputPreview, v => configuration.ShowInputPreview = v);
        Hint(L.ShowInputPreviewHint);
        Toggle(L.ShowCommandHelp, configuration.ShowCommandHelp, v => configuration.ShowCommandHelp = v);
        Hint(L.TranslateHint);
        Toggle(L.KeepInputFocus, configuration.KeepInputFocus, v => configuration.KeepInputFocus = v);
        Toggle(L.LockWindow, configuration.LockWindow, v => configuration.LockWindow = v);
        Hint(L.TabShortcutHint);

        DrawLongMessages();

        Theme.Heading(L.RangeHeading);
        range.Draw();
        Hint(L.LimitChatRangeHint);

        Theme.Heading(L.HistoryHeading);

        var limit = configuration.MaxChatMessages;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.SliderInt(L.MessagesInMemory, ref limit, 100, 2000))
            configuration.MaxChatMessages = limit;
        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        Toggle(L.SaveHistory, configuration.SaveHistory, v => configuration.SaveHistory = v);
        Hint(L.SaveHistoryHint);
        if (ImGui.Button(L.OpenFolder))
            archive.OpenFolder();

        DrawMentions();
        DrawCharacters();
        DrawLanguage();
    }

    /// <summary>Wie lange Nachrichten für Leser ohne Plugin aussehen.</summary>
    private void DrawLongMessages()
    {
        Theme.Heading(L.LongMessagesHeading);

        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        using (var combo = ImRaii.Combo(L.ContinuationMarkLabel, L.MarkName(configuration.ContinuationMark)))
        {
            if (combo.Success)
            {
                foreach (var mark in Enum.GetValues<ContinuationMark>())
                {
                    if (!ImGui.Selectable(L.MarkName(mark), mark == configuration.ContinuationMark))
                        continue;

                    configuration.ContinuationMark = mark;
                    saveConfiguration();
                }
            }
        }

        Hint(L.ContinuationMarkHint);

        var pause = (float)PartPacing.PauseOf(configuration.PartPauseSeconds).TotalSeconds;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.SliderFloat(L.PartPause, ref pause, PartPacing.Shortest, PartPacing.Longest, "%.1f s",
                ImGuiSliderFlags.AlwaysClamp))
        {
            configuration.PartPauseSeconds = pause;
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();
        Hint(L.PartPauseHint);

        Hint(L.SplitPointsHint);
    }

    /// <summary>Jeder Charakter hat eigene Einstellungen; hier bekommen alle dieselben.</summary>
    private void DrawCharacters()
    {
        var others = characterSettings.OtherCount;
        if (others == 0)
            return;

        Theme.Heading(L.CharactersHeading);

        // Strg verhindert, dass ein Fehlklick die Einstellungen der anderen überschreibt.
        using (ImRaii.Disabled(!ImGui.GetIO().KeyCtrl))
        {
            if (ImGui.Button(L.CopyToCharacters(others)))
            {
                characterSettings.CopyToOthers();
                saveConfiguration();
                copiedAt = Environment.TickCount64;
            }
        }

        if (Environment.TickCount64 - copiedAt < 4000)
        {
            ImGui.SameLine();
            ImGui.TextColored(Theme.Gold, L.CopiedToCharacters);
        }

        Hint(L.CopyToCharactersHint);
    }

    private void DrawMentions()
    {
        Theme.Heading(L.MentionHeading);

        Toggle(L.HighlightMentions, configuration.HighlightMentions, v => configuration.HighlightMentions = v);

        var words = configuration.MentionWords;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.InputText(L.MentionWords, ref words, 200))
            configuration.MentionWords = words;
        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        static string Name(int sound) => sound == 0 ? L.SoundOff : $"<se.{sound}>";

        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        using var combo = ImRaii.Combo(L.NotificationSound, Name(configuration.NotificationSound));
        if (!combo.Success)
            return;

        for (var sound = 0; sound <= GameSound.Count; sound++)
        {
            if (!ImGui.Selectable(Name(sound), sound == configuration.NotificationSound))
                continue;

            configuration.NotificationSound = sound;
            saveConfiguration();
            GameSound.Play(sound);
        }
    }

    private void DrawFont()
    {
        var chosen = configuration.ChosenFont();
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        using (var combo = ImRaii.Combo(L.ChatFontLabel, L.FontName(chosen)))
        {
            if (combo.Success)
            {
                foreach (var font in ChatFontOrder)
                {
                    if (ImGui.Selectable(L.FontName(font), font == chosen))
                    {
                        configuration.Font = font;
                        saveConfiguration();
                    }

                    if (!ImGui.IsItemHovered())
                        continue;

                    using var hint = ImRaii.Tooltip();
                    ImGui.PushTextWrapPos(ImGui.GetFontSize() * 28);
                    ImGui.TextUnformatted(L.FontHint(font));
                    ImGui.PopTextWrapPos();
                }
            }
        }

        Hint(L.FontHint(chosen));
        if (chosen == ChatFont.ArialNarrow && fonts.ShowsSubstitute)
            Hint(L.FontSubstituteHint);
    }

    private void DrawLanguage()
    {
        Theme.Heading(L.LanguageHeading);

        // Sprachnamen stehen in ihrer eigenen Sprache, damit man sie immer findet.
        string Name(UiLanguage language) => language switch
        {
            UiLanguage.German => "Deutsch",
            UiLanguage.English => "English",
            UiLanguage.French => "Français",
            UiLanguage.Japanese => "日本語",
            _ => L.LanguageAutomatic,
        };

        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        using var combo = ImRaii.Combo("##language", Name(configuration.Language));
        if (!combo.Success)
            return;

        foreach (var language in Enum.GetValues<UiLanguage>())
        {
            if (ImGui.Selectable(Name(language), language == configuration.Language))
            {
                configuration.Language = language;
                saveConfiguration();
            }
        }
    }

    private void DrawDisplay()
    {
        Theme.Heading(L.DisplayHeading);

        // Der Spiel-Look hat einen eigenen Wert: Dort reicht der Regler bis ganz schwarz.
        var gameLook = configuration.GameLook;
        var opacity = (gameLook ? configuration.GameBackgroundOpacity() : configuration.WindowOpacity) * 100f;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.SliderFloat(L.Opacity, ref opacity, 0f, 100f, "%.0f %%", ImGuiSliderFlags.AlwaysClamp))
        {
            if (gameLook)
                configuration.GameOpacity = opacity / 100f;
            else
                configuration.WindowOpacity = opacity / 100f;
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        if (gameLook)
            Hint(L.GameOpacityHint);

        Toggle(L.GameLook, configuration.GameLook, v => configuration.GameLook = v);
        Hint(L.GameLookHint);
        Toggle(L.CompactLook, configuration.CompactLook, v => configuration.CompactLook = v);
        Hint(configuration.GameLook ? L.CompactLookGameHint : L.CompactLookHint);
        DrawFont();
        Hint(L.FontSizeHint);
        Toggle(L.ShowTimestamps, configuration.ShowTimestamps, v => configuration.ShowTimestamps = v);
        Toggle(L.ShowWorldNames, configuration.ShowWorldNames, v => configuration.ShowWorldNames = v);
        Toggle(L.HideNames, configuration.HideNames, v => configuration.HideNames = v);
        Hint(L.HideNamesHint);
        DrawHiddenMarkers();

        DrawColors();

        ImGui.Spacing();
        ImGui.TextColored(ChatColors.Emote, L.SampleAction);
        ImGui.SameLine(0, 0);
        ImGui.TextColored(ChatColors.Speech, L.SampleSpeech);
        ImGui.TextColored(ChatColors.Speech, L.SampleFarewell);
        ImGui.SameLine(0, 0);
        ImGui.TextColored(ChatColors.Emote, L.SampleWave);
    }

    private void DrawHiddenMarkers()
    {
        ImGui.Spacing();
        ImGui.TextUnformatted(L.HideRpMarkers);
        foreach (var mark in HighlightSegmenter.AllMarks)
        {
            using var id = ImRaii.PushId($"hide{mark}");
            Toggle(
                L.ColorName(ChatPalette.ForMark(mark)!.Value),
                configuration.HiddenMarkers.Contains(mark),
                hide =>
                {
                    if (hide)
                        configuration.HiddenMarkers.Add(mark);
                    else
                        configuration.HiddenMarkers.Remove(mark);
                });
        }

        Hint(L.HideRpMarkersHint);
    }

    // Beim Ziehen in der Farbauswahl ändert sich der Wert ständig; gespeichert wird beim Loslassen.
    private bool colorsChanged;

    private void DrawColors()
    {
        Theme.Heading(L.ColorsHeading);

        foreach (var key in Enum.GetValues<ChatColor>())
        {
            using var id = ImRaii.PushId((int)key);

            if (key == ChatColor.Damage)
            {
                ImGui.Spacing();
                ImGui.TextDisabled(L.BattleColorsHeading);
            }

            if (key == ChatColor.MarkerStar)
            {
                ImGui.Spacing();
                ImGui.TextDisabled(L.MarkerColorsHeading);
                Hint(L.MarkerColorsHint);
            }

            var color = ChatColors.Get(key);
            if (ImGui.ColorEdit4(L.ColorName(key), ref color, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha))
            {
                configuration.Colors[key] = color;
                colorsChanged = true;
            }

            if (configuration.Colors.ContainsKey(key))
            {
                ImGui.SameLine();
                if (ImGui.SmallButton(L.Reset))
                {
                    configuration.Colors.Remove(key);
                    colorsChanged = true;
                }
            }
        }

        using (ImRaii.Disabled(configuration.Colors.Count == 0))
        {
            if (ImGui.Button(L.ResetAllColors))
            {
                configuration.Colors.Clear();
                colorsChanged = true;
            }
        }

        if (colorsChanged && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            colorsChanged = false;
            saveConfiguration();
        }
    }

    /// <summary>Alle Versionen, neueste zuerst und aufgeklappt.</summary>
    private static void DrawChanges()
    {
        var culture = CultureInfo.GetCultureInfo(L.Code);

        foreach (var release in Changelog.Releases)
        {
            var open = release == Changelog.Releases[0] ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
            if (!ImGui.CollapsingHeader(
                    $"{release.Version}  ·  {release.Date.ToString("d", culture)}###{release.Version}", open))
            {
                continue;
            }

            foreach (var change in release.Changes)
            {
                ImGui.Bullet();
                Theme.Wrapped(change.Text);
            }

            ImGui.Spacing();
        }
    }

    private void DrawAbout()
    {
        var icon = textures.GetFromFile(Path.Combine(imageDirectory, "emblem.png")).GetWrapOrDefault();
        if (icon is not null)
            ImGui.Image(icon.Handle, new Vector2(96, 96) * ImGuiHelpers.GlobalScale);

        ImGui.TextUnformatted($"RP Companion {typeof(Plugin).Assembly.GetName().Version}");

        const string koFiUrl = "https://ko-fi.com/colvar";
        if (ImGui.Button(L.SupportOnKoFi))
            Util.OpenLink(koFiUrl);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(koFiUrl);

        Theme.Heading(L.CommandsHeading);
        Command("/rpchat", L.CommandChat);
        Command("/rpconfig", L.CommandSettings);

        static void Command(string command, string description)
        {
            ImGui.TextColored(Theme.Gold, command);
            ImGui.SameLine(ImGui.GetFontSize() * 7);
            ImGui.TextUnformatted(description);
        }
    }

    private void Toggle(string label, bool value, Action<bool> apply)
    {
        if (ImGui.Checkbox(label, ref value))
        {
            apply(value);
            saveConfiguration();
        }
    }

    private static void Hint(string text)
    {
        using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.Muted);
        Theme.Wrapped(text);
    }
}
