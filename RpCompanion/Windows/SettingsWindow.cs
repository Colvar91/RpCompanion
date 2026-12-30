using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;
using RpCompanion.Windows.Settings;

namespace RpCompanion.Windows;

/// <summary>
/// Das Einstellungsfenster: oben der Banner, links Suche und Seiten, rechts die gewählte Seite.
/// Was auf den Seiten steht, siehe <see cref="SettingsPages"/>.
/// </summary>
public sealed class SettingsWindow : ThemedWindow, IDisposable
{
    public enum Page
    {
        Chat,
        Writing,
        Tabs,
        Messenger,
        Mentions,
        Range,
        Style,
        Colors,
        Messages,
        Profile,
        People,
        General,
        Changes,
        About,
    }

    /// <summary>Die feste Größe des Fensters bei Skalierung 1.</summary>
    public static readonly Vector2 FixedSize = new(860, 750);

    private const float BannerHeight = 112;
    private const float SidebarWidth = 184;

    /// <param name="About">Ein Satz unter der Überschrift.</param>
    /// <param name="Preview">Darüber bleibt die Vorschau des Chats stehen.</param>
    /// <param name="Keywords">
    /// Seiten mit eigenem Aufbau zeigt die Suche nicht selbst, sondern führt zu ihnen; danach
    /// schaut sie dort.
    /// </param>
    private sealed record PageInfo(
        Page Id, FontAwesomeIcon Icon, Func<string> Title, Func<string> About, Action Draw,
        bool Preview = false, Func<string[]>? Keywords = null);

    private readonly (Func<string> Title, PageInfo[] Pages)[] groups;
    private readonly PageInfo[] pages;
    private readonly Motion motion;
    private readonly SettingsUi ui;
    private readonly SettingsFonts fonts;
    private readonly AnimatedBanner banner;
    private readonly ChatPreview preview;
    private readonly TabsPage tabsPage;
    private readonly ProfileStore profiles;
    private readonly Func<LoggedInCharacter?> character;

    private PageInfo current;
    private double pageSince;
    private double openSince;
    private bool wasSearching;

    // Aus dem vorigen Bild: Beides wird vor dem gezeichnet, wovon es abhängt.
    private bool searchActive;
    private int hits;

    public SettingsWindow(
        Configuration configuration,
        Action saveConfiguration,
        ITextureProvider textures,
        string imageDirectory,
        ChatArchive archive,
        CharacterSettingsStore characterSettings,
        ChatFonts chatFonts,
        IUiBuilder uiBuilder,
        IPluginLog log,
        FontFiles fontFiles,
        Func<LoggedInCharacter?> character,
        ChatRangeControls range,
        ProfileStore profiles,
        NameMask mask,
        Action<string, string?> showProfile)
        : base("RP Companion###RpCompanionSettings")
    {
        this.profiles = profiles;
        this.character = character;
        motion = new Motion(() => uiBuilder.ShouldUseReducedMotion);
        ui = new SettingsUi(motion, saveConfiguration);
        fonts = new SettingsFonts(uiBuilder, log, fontFiles, Titles);
        banner = new AnimatedBanner(textures, imageDirectory);
        preview = new ChatPreview(configuration, chatFonts, motion);
        tabsPage = new TabsPage(configuration, saveConfiguration, chatFonts);

        var content = new SettingsPages(configuration, saveConfiguration, archive, characterSettings, fonts, range);
        var colors = new ColorsPage(configuration, saveConfiguration);

        // Profile haben ihre eigene Datei; wer sie bearbeitet, muss die Einstellungen nicht speichern.
        var profileUi = new SettingsUi(motion, profiles.Save);
        var profile = new ProfilePage(profiles, character, () =>
        {
            if (character() is { } me)
                showProfile(me.Name, me.World);
        });
        var people = new PeoplePage(profiles, configuration, mask, character, showProfile);
        var changes = new ChangesPage();
        var about = new AboutPage(textures, imageDirectory, fonts);

        groups =
        [
            (() => L.GroupChat,
            [
                new(Page.Chat, FontAwesomeIcon.WindowMaximize, () => L.ChatWindowHeading, () => L.AboutChatPage,
                    () => content.DrawChat(ui)),
                new(Page.Writing, FontAwesomeIcon.PenNib, () => L.PageWriting, () => L.AboutWritingPage,
                    () => content.DrawWriting(ui)),
                new(Page.Tabs, FontAwesomeIcon.LayerGroup, () => L.PageTabs, () => L.AboutTabsPage,
                    () => tabsPage.Draw(ui), Keywords: () => TabsPage.Keywords),
                new(Page.Messenger, FontAwesomeIcon.Comments, () => L.MessengerTitle, () => L.AboutMessengerPage,
                    () => content.DrawMessenger(ui)),
                new(Page.Mentions, FontAwesomeIcon.Bell, () => L.MentionHeading, () => L.AboutMentionsPage,
                    () => content.DrawMentions(ui)),
                new(Page.Range, FontAwesomeIcon.StreetView, () => L.RangeHeading, () => L.AboutRangePage,
                    () => content.DrawRange(ui)),
            ]),
            (() => L.GroupAppearance,
            [
                new(Page.Style, FontAwesomeIcon.Palette, () => L.PageStyle, () => L.AboutStylePage,
                    () => content.DrawStyle(ui), Preview: true),
                new(Page.Colors, FontAwesomeIcon.Tint, () => L.ColorsHeading, () => L.AboutColorsPage,
                    () => colors.Draw(ui), Preview: true),
                new(Page.Messages, FontAwesomeIcon.CommentDots, () => L.PageMessages, () => L.AboutMessagesPage,
                    () => content.DrawMessages(ui), Preview: true),
            ]),
            (() => L.GroupRoleplay,
            [
                new(Page.Profile, FontAwesomeIcon.IdCard, () => L.PageProfile, () => L.AboutProfilePage, () =>
                    {
                        profileUi.Begin(PageAge);
                        profile.Draw(profileUi);
                    },
                    Keywords: () => ProfilePage.Keywords),
                new(Page.People, FontAwesomeIcon.AddressBook, () => L.PagePeople, () => L.AboutPeoplePage,
                    () => people.Draw(ui), Keywords: () => PeoplePage.Keywords),
            ]),
            (() => L.GroupPlugin,
            [
                new(Page.General, FontAwesomeIcon.SlidersH, () => L.PageGeneral, () => L.AboutGeneralPage,
                    () => content.DrawGeneral(ui)),
                new(Page.Changes, FontAwesomeIcon.ClipboardList, () => L.PageChanges, () => L.AboutChangesPage,
                    () => changes.Draw(ui, PageAge), Keywords: () => [L.PageChanges]),
                new(Page.About, FontAwesomeIcon.InfoCircle, () => L.PageAbout, () => L.AboutAboutPage,
                    () => about.Draw(ui), Keywords: () => [L.PageAbout, L.CommandsHeading, L.SupportOnKoFi, "/rpchat /rpconfig /rpsnoop /rpprofile"]),
            ]),
        ];
        pages = [.. groups.SelectMany(group => group.Pages)];
        current = pages[0];

        // Immer dieselbe Größe, auch wenn jemand früher eine andere gezogen hat.
        Size = FixedSize;
        SizeCondition = ImGuiCond.Always;

        // Ohne Titelleiste: Der Banner ist der Kopf des Fensters und dient auch zum Verschieben.
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    }

    public void Dispose() => fonts.Dispose();

    private float PageAge => (float)(ImGui.GetTime() - pageSince);

    private string Titles() => string.Concat(pages.Select(page => page.Title())) + L.SearchTitle;

    public override void OnOpen() => openSince = pageSince = ImGui.GetTime();

    // Wer das Fenster beim Schreiben schließt, verlässt das Feld nicht.
    public override void OnClose() => profiles.Save();

    /// <summary>Die feste Größe, auf einem kleinen Bildschirm so viel davon, wie hineinpasst.</summary>
    /// <param name="screen">Der Bildschirm in Pixeln.</param>
    public static Vector2 SizeFor(Vector2 screen, float scale) => Vector2.Min(FixedSize, screen / scale);

    public override void PreDraw()
    {
        base.PreDraw();
        Size = SizeFor(ImGui.GetMainViewport().Size, ImGuiHelpers.GlobalScale);

        // Kein Innenabstand, damit der Banner bis an den Rand reicht.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);

        // Beim Öffnen blendet es kurz ein.
        var entrance = motion.Entrance((float)(ImGui.GetTime() - openSince), 0.22f);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * (0.05f + 0.95f * entrance));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(2);
        base.PostDraw();
    }

    public void Open(Page page)
    {
        Show(pages.First(info => info.Id == page));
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

    private void Show(PageInfo page)
    {
        ui.Search = string.Empty;
        wasSearching = false;
        if (page != current)
            pageSince = ImGui.GetTime();

        current = page;
    }

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var margin = 10 * scale;

        // Die Bereiche unter dem Banner bekommen wieder ihren normalen Innenabstand.
        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(margin));

        var width = ImGui.GetWindowWidth();
        var top = BannerHeight * scale;
        banner.Draw(new Vector2(width, top), motion.Reduced);
        DrawCloseButton(width);

        ImGui.SetCursorPos(new Vector2(margin, top));
        var height = ImGui.GetWindowHeight() - top - margin;
        using (var sidebar = ImRaii.Child(
            "##sidebar", new Vector2(SidebarWidth * scale, height), false, ImGuiWindowFlags.NoBackground))
        {
            if (sidebar.Success)
            {
                DrawSidebar();
                SettingsUi.FadeEdges();
            }
        }

        ImGui.SameLine(0, margin + 4 * scale);

        // Beim Wechsel zwischen Seite und Suche beginnt der Auftritt von vorn, nicht bei jedem Buchstaben.
        if (wasSearching != ui.Searching)
        {
            wasSearching = ui.Searching;
            pageSince = ImGui.GetTime();
        }

        ui.Begin(PageAge);
        using var content = ImRaii.Child(
            "##content", new Vector2(width - ImGui.GetCursorPosX() - margin, height), false,
            ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!content.Success)
            return;

        if (ui.Searching)
            DrawResults();
        else
            DrawPage();
    }

    private void DrawPage()
    {
        var scale = ImGuiHelpers.GlobalScale;
        ui.Header(current.Icon, current.Title(), current.About(), fonts);

        // In einem niedrigen Fenster scrollt die Vorschau mit, sonst bliebe kaum Platz darunter.
        var pinned = ImGui.GetContentRegionAvail().Y > (ChatPreview.Height + 150) * scale;
        if (current.Preview && pinned)
        {
            preview.Draw();
            ImGui.Dummy(new Vector2(0, 2 * scale));
        }

        // Die Tab-Seite hat zwei Spalten, die jede für sich scrollen.
        if (current.Id == Page.Tabs)
        {
            current.Draw();
            return;
        }

        using var body = ImRaii.Child($"##page{current.Id}", Vector2.Zero, false, ImGuiWindowFlags.NoBackground);
        if (!body.Success)
            return;

        if (current.Preview && !pinned)
        {
            preview.Draw();
            ImGui.Dummy(new Vector2(0, 2 * scale));
        }

        current.Draw();
        SettingsUi.FadeEdges();
    }

    /// <summary>Was zur Suche passt, nach Seiten sortiert.</summary>
    private void DrawResults()
    {
        ui.Header(FontAwesomeIcon.Search, L.SearchTitle, L.SearchHits(hits), fonts);

        using var body = ImRaii.Child("##results", Vector2.Zero, false, ImGuiWindowFlags.NoBackground);
        if (!body.Success)
            return;

        PageInfo? chosen = null;
        foreach (var page in pages.Where(page => page.Keywords is null))
        {
            ui.HeadResultsWith(() =>
            {
                if (DrawResultHeading(page))
                    chosen = page;
            });
            page.Draw();
        }

        // Seiten mit eigenem Aufbau stehen am Ende als Verweis.
        ui.HeadResultsWith(() => { });
        foreach (var page in pages.Where(page => page.Keywords is not null))
        {
            var found = page.Keywords!().Where(word => SettingsSearch.Matches(ui.Search, word)).Take(4).ToList();
            if (found.Count == 0 && !SettingsSearch.Matches(ui.Search, page.Title()))
                continue;

            using var card = ui.BeginCard(page.Icon, page.Title());
            if (ui.Shows([page.Title(), .. found])
                && ui.Link(page.About(), found.Count > 0 ? string.Join(" · ", found) : null))
            {
                chosen = page;
            }
        }

        hits = ui.Hits;
        if (hits == 0)
            DrawNothingFound();

        SettingsUi.FadeEdges();
        if (chosen is not null)
            Show(chosen);
    }

    /// <summary>Von welcher Seite die Treffer darunter sind; ein Klick führt dorthin.</summary>
    private bool DrawResultHeading(PageInfo page)
    {
        var scale = ImGuiHelpers.GlobalScale;
        using var id = ImRaii.PushId($"heading{page.Id}");
        var title = page.Title();
        var start = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcTextSize(title).X + 44 * scale, ImGui.GetTextLineHeight() + 8 * scale);
        var clicked = ImGui.InvisibleButton("##open", size);
        var hover = motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered());
        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        var color = Vector4.Lerp(Theme.Muted, Theme.Gold, hover);
        var middle = start.Y + size.Y / 2;
        SettingsUi.Icon(new Vector2(start.X + 10 * scale, middle), page.Icon, color, 0.85f);
        SettingsUi.Text(new Vector2(start.X + 24 * scale, start.Y + 4 * scale), color, title);
        SettingsUi.Chevron(
            new Vector2(start.X + size.X - 10 * scale + 3 * scale * hover, middle), -MathF.PI / 2, SettingsUi.Color(color));
        return clicked;
    }

    private void DrawNothingFound()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var bob = motion.Reduced ? 0 : MathF.Sin((float)ImGui.GetTime() * 1.8f) * 3 * scale;
        SettingsUi.Icon(start + new Vector2(width / 2, 60 * scale + bob), FontAwesomeIcon.Search, Theme.Muted with { W = 0.5f }, 2.2f);

        var y = start.Y + 98 * scale;
        Centered(L.SearchNothing(ui.Search.Trim()), Vector4.One with { W = 0.9f });
        Centered(L.SearchNothingHint, Theme.Muted);

        void Centered(string text, Vector4 color)
        {
            var size = ImGui.CalcTextSize(text, false, width);
            SettingsUi.Text(new Vector2(start.X + (width - size.X) / 2, y), color, text, width);
            y += size.Y + 5 * scale;
        }
    }

    /// <summary>Runder Schließen-Knopf oben rechts auf dem Banner.</summary>
    private void DrawCloseButton(float windowWidth)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = 26 * scale;

        ImGui.SetCursorPos(new Vector2(windowWidth - side - 9 * scale, 9 * scale));
        if (ImGui.InvisibleButton("##close", new Vector2(side)))
            IsOpen = false;

        var hover = motion.To(ImGui.GetID("##close"), ImGui.IsItemHovered());
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var draw = ImGui.GetWindowDrawList();
        draw.AddCircleFilled(
            center, side / 2 + scale * hover,
            SettingsUi.Color(Vector4.Lerp(new Vector4(0f, 0f, 0f, 0.45f), Theme.Accent, hover)));

        // Das Kreuz dreht sich unter der Maus um ein Viertel.
        var arm = 4.5f * scale;
        var color = SettingsUi.Color(Vector4.Lerp(Theme.Gold, Vector4.One, hover));
        for (var i = 0; i < 2; i++)
        {
            var angle = MathF.PI * (0.25f + 0.5f * i + 0.5f * hover);
            var end = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * arm;
            draw.AddLine(center - end, center + end, color, 2 * scale);
        }
    }

    private void DrawSidebar()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var width = ImGui.GetContentRegionAvail().X;
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        DrawSearch(width);

        // Die Markierung liegt unter den Einträgen, wird aber erst danach bekannt.
        draw.ChannelsSplit(2);
        draw.ChannelsSetCurrent(1);
        var origin = ImGui.GetCursorScreenPos();
        var height = ImGui.GetTextLineHeight() + 11 * scale;
        var marked = 0f;

        foreach (var (title, entries) in groups)
        {
            var heading = ImGui.GetCursorScreenPos() + new Vector2(6 * scale, 10 * scale);
            SettingsUi.Text(heading, Theme.Muted with { W = 0.75f }, title());
            ImGui.Dummy(new Vector2(width, ImGui.GetTextLineHeight() + 13 * scale));

            foreach (var page in entries)
            {
                if (page == current)
                    marked = ImGui.GetCursorScreenPos().Y - origin.Y;

                DrawEntry(page, new Vector2(width, height));
            }
        }

        draw.ChannelsSetCurrent(0);
        var visible = motion.To(ImGui.GetID("marked"), !ui.Searching);
        var y = motion.To(ImGui.GetID("mark"), marked, 17f);
        if (visible > 0.01f)
        {
            using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * visible);
            var min = origin + new Vector2(0, y);
            var max = min + new Vector2(width, height);
            SettingsUi.Gradient(
                draw, min, max, 8 * scale, Theme.Accent with { W = 0.62f }, Theme.Accent with { W = 0.10f }, horizontal: true);
            draw.AddRectFilled(
                min + new Vector2(0, 6 * scale), new Vector2(min.X + 3 * scale, max.Y - 6 * scale),
                SettingsUi.Color(Theme.Gold), 2 * scale);
        }

        draw.ChannelsMerge();
        DrawCharacter(width);
    }

    private void DrawEntry(PageInfo page, Vector2 size)
    {
        var scale = ImGuiHelpers.GlobalScale;
        using var id = ImRaii.PushId((int)page.Id);
        var min = ImGui.GetCursorScreenPos();
        if (ImGui.InvisibleButton("##entry", size))
            Show(page);

        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        var on = motion.To(ImGui.GetID("on"), page == current && !ui.Searching);
        var hover = motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered());
        ImGui.GetWindowDrawList().AddRectFilled(
            min, min + size, SettingsUi.Color(Vector4.One, 0.045f * hover * (1f - on)), 8 * scale);

        var slide = 3 * scale * MathF.Max(on, hover);
        SettingsUi.Icon(
            min + new Vector2(20 * scale + slide, size.Y / 2), page.Icon,
            Vector4.Lerp(Vector4.Lerp(Theme.Muted, Theme.Gold, hover), Theme.Gold, on), 0.95f);
        SettingsUi.Text(
            min + new Vector2(38 * scale + slide, 6 * scale),
            Vector4.One with { W = 0.72f + 0.28f * MathF.Max(on, hover) }, page.Title());
    }

    private void DrawSearch(float width)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos() + new Vector2(0, 2 * scale);
        var size = new Vector2(width, ImGui.GetTextLineHeight() + 13 * scale);
        var clear = size.Y;

        // Rahmen und Lupe sind selbst gezeichnet, das Feld darin ist durchsichtig.
        var focus = motion.To(ImGui.GetID("focus"), searchActive);
        SettingsUi.Glow(draw, min, min + size, size.Y / 2, Theme.Accent, 0.22f * focus);
        draw.AddRectFilled(min, min + size, SettingsUi.Color(new Vector4(0.145f, 0.135f, 0.20f, 1f)), size.Y / 2);
        draw.AddRect(
            min, min + size, SettingsUi.Color(Vector4.Lerp(Theme.Gold with { W = 0.20f }, Theme.Accent, focus)),
            size.Y / 2, ImDrawFlags.None, scale);
        SettingsUi.Icon(
            min + new Vector2(17 * scale, size.Y / 2), FontAwesomeIcon.Search,
            Vector4.Lerp(Theme.Muted, Theme.Gold, focus), 0.8f);

        ImGui.SetCursorScreenPos(min + new Vector2(28 * scale, 0));
        ImGui.SetNextItemWidth(width - 28 * scale - (ui.Searching ? clear : 8 * scale));
        var search = ui.Search;
        using (ImRaii.PushColor(ImGuiCol.FrameBg, 0u).Push(ImGuiCol.FrameBgHovered, 0u).Push(ImGuiCol.FrameBgActive, 0u)
            .Push(ImGuiCol.TextDisabled, SettingsUi.Color(Theme.Muted)))
        {
            using var frame = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(4, 6.5f) * scale);
            if (ImGui.InputTextWithHint("##search", L.SearchHint, ref search, 60))
                ui.Search = search;
        }

        searchActive = ImGui.IsItemActive();
        if (ui.Searching)
        {
            var corner = min + new Vector2(width - clear, 0);
            ImGui.SetCursorScreenPos(corner);
            if (ImGui.InvisibleButton("##clear", new Vector2(clear)))
                ui.Search = string.Empty;

            var over = motion.To(ImGui.GetID("##clear"), ImGui.IsItemHovered());
            if (ImGui.IsItemHovered())
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                Theme.Tooltip(L.SearchClear);
            }

            SettingsUi.Icon(
                corner + new Vector2(clear / 2), FontAwesomeIcon.Times, Vector4.Lerp(Theme.Muted, Vector4.One, over), 0.8f);
        }

        ImGui.SetCursorScreenPos(min + new Vector2(0, size.Y));
        ImGui.Dummy(Vector2.Zero);
    }

    /// <summary>Jeder Charakter hat seine eigenen Einstellungen; hier sieht man, wessen man ändert.</summary>
    private void DrawCharacter(float width)
    {
        if (character()?.Name is not { Length: > 0 } name)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var size = new Vector2(width, 2 * line + 16 * scale);
        ImGui.SetCursorPosY(Math.Max(ImGui.GetCursorPosY() + 12 * scale, ImGui.GetWindowHeight() - size.Y));

        var min = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, min + size, SettingsUi.Color(Vector4.One, 0.035f), 9 * scale);
        draw.AddRect(min, min + size, SettingsUi.Color(Theme.Gold, 0.14f), 9 * scale, ImDrawFlags.None, scale);

        var center = min + new Vector2(22 * scale, size.Y / 2);
        draw.AddCircleFilled(center, 13 * scale, SettingsUi.Color(Theme.Accent, 0.25f));
        SettingsUi.Icon(center, FontAwesomeIcon.User, Theme.Gold, 0.85f);

        // Ein langer Name endet am Rand.
        draw.PushClipRect(min, min + size - new Vector2(6 * scale, 0), true);
        SettingsUi.Text(min + new Vector2(43, 7) * scale, Theme.Muted, L.SettingsFor);
        SettingsUi.Text(min + new Vector2(43 * scale, 9 * scale + line), Theme.Gold, name);
        draw.PopClipRect();
        ImGui.Dummy(size);
    }
}
