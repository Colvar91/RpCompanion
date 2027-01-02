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
/// Die Ersteinrichtung: ein kleines Fenster, das beim ersten Start die wichtigsten Einstellungen
/// Schritt für Schritt abfragt. Alles gilt sofort, der Chat daneben zeigt es gleich.
/// </summary>
public sealed class SetupWindow : BannerWindow, IDisposable
{
    /// <summary>Die feste Größe des Fensters bei Skalierung 1.</summary>
    public static readonly Vector2 FixedSize = new(580, 530);

    private const float BannerHeight = 92;
    private const float FooterHeight = 48;

    private sealed record Step(FontAwesomeIcon Icon, Func<string> Title, Func<string> About, Action Draw);

    private readonly Configuration configuration;
    private readonly Action save;
    private readonly SettingsWindow settings;
    private readonly ChatFonts chatFonts;
    private readonly SettingsUi ui;
    private readonly SettingsFonts fonts;
    private readonly StarterTabs tabs;
    private readonly Step[] steps;

    private int current;
    private double stepSince;
    private bool center;

    public SetupWindow(
        Configuration configuration,
        Action saveConfiguration,
        SettingsWindow settings,
        ITextureProvider textures,
        string imageDirectory,
        ChatFonts chatFonts,
        IUiBuilder uiBuilder,
        IPluginLog log,
        FontFiles fontFiles)
        : base(
            "RP Companion###RpCompanionSetup", FixedSize, BannerHeight, new AnimatedBanner(textures, imageDirectory),
            new Motion(() => uiBuilder.ShouldUseReducedMotion))
    {
        this.configuration = configuration;
        save = saveConfiguration;
        this.settings = settings;
        this.chatFonts = chatFonts;
        ui = new SettingsUi(Motion, saveConfiguration);
        fonts = new SettingsFonts(uiBuilder, log, fontFiles, Titles);
        tabs = new StarterTabs(configuration);
        steps =
        [
            new(FontAwesomeIcon.FeatherAlt, () => L.SetupWelcome, () => L.AboutSetupWelcome, DrawWelcome),
            new(FontAwesomeIcon.Palette, () => L.GroupAppearance, () => L.AboutStylePage, DrawLook),
            new(FontAwesomeIcon.WindowMaximize, () => L.ChatWindowHeading, () => L.AboutSetupChat, DrawChat),
            new(FontAwesomeIcon.PenNib, () => L.SetupWriting, () => L.AboutSetupWriting, DrawWriting),
            new(FontAwesomeIcon.Bell, () => L.MentionHeading, () => L.AboutMentionsPage, DrawMentions),
            new(FontAwesomeIcon.Check, () => L.SetupDone, () => L.AboutSetupDone, DrawDone),
        ];

        // Im Spiel drückt man ständig Escape; das soll die Einrichtung nicht beenden.
        RespectCloseHotkey = false;
    }

    public void Dispose() => fonts.Dispose();

    protected override float Margin => 14 * ImGuiHelpers.GlobalScale;

    private bool AtEnd => current == steps.Length - 1;

    private string Titles() => string.Concat(steps.Select(step => step.Title()));

    /// <summary>Öffnet sie von vorn, in der Mitte des Bildschirms.</summary>
    public void Open()
    {
        Show(0);
        center = true;
        IsOpen = true;
        BringToFront();
    }

    public override void OnOpen()
    {
        base.OnOpen();
        stepSince = ImGui.GetTime();
    }

    public override void PreDraw()
    {
        base.PreDraw();

        // Nur beim Öffnen, danach lässt es sich verschieben.
        var screen = ImGui.GetMainViewport();
        Position = center ? screen.Pos + (screen.Size - Size!.Value * ImGuiHelpers.GlobalScale) / 2 : null;
        PositionCondition = ImGuiCond.Always;
        center = false;
    }

    // Wer abbricht, wird beim nächsten Start nicht noch einmal gefragt.
    protected override void Close()
    {
        IsOpen = false;
        configuration.SetupPending = false;
        save();
    }

    private void Show(int step)
    {
        current = Math.Clamp(step, 0, steps.Length - 1);
        stepSince = ImGui.GetTime();
    }

    protected override void DrawContent(float margin, float height)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var left = ImGui.GetCursorPosX();
        var bottom = ImGui.GetCursorPosY() + height;
        var step = steps[current];

        ui.Begin((float)(ImGui.GetTime() - stepSince));
        ui.Header(step.Icon, step.Title(), step.About(), fonts);

        ImGui.SetCursorPosX(left);
        var size = new Vector2(ImGui.GetWindowWidth() - 2 * margin, bottom - FooterHeight * scale - ImGui.GetCursorPosY());
        using (var body = ImRaii.Child($"##step{current}", size, false, ImGuiWindowFlags.NoBackground))
        {
            if (body.Success)
            {
                step.Draw();
                SettingsUi.FadeEdges();
            }
        }

        DrawFooter(new Vector2(left, bottom - FooterHeight * scale), size.X);
    }

    // ---- Schritte ----

    private void DrawWelcome()
    {
        settings.Content.DrawLanguage(ui);
        using var card = ui.BeginCard(FontAwesomeIcon.InfoCircle, L.SetupHeading);
        ui.Note(L.SetupWelcomeNote);
    }

    private void DrawLook()
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Palette, L.StyleHeading);
        settings.Content.DrawLookPicker(ui);

        // Erst beim Loslassen: Jede Größe wird eigens geladen.
        ui.SliderOnRelease(
            L.FontSize, tabs.FontSize == 0 ? chatFonts.DefaultSize : tabs.FontSize, ChatFonts.MinSize, ChatFonts.MaxSize,
            "%d px", v => tabs.FontSize = v, L.SetupFontSizeHint);
    }

    private void DrawChat()
    {
        using var card = ui.BeginCard(FontAwesomeIcon.LayerGroup, L.PageTabs);
        if (ui.Shows(L.SetupTabs, L.SetupTabsHint))
        {
            ui.Label(L.SetupTabs, L.SetupTabsHint);

            // Mit dem Messenger gibt es für Geflüstertes keinen Tab.
            var choices = StarterTabs.Choices.Where(preset => preset != TabPreset.Tell || !configuration.Messenger).ToList();
            var clicked = ui.Chips("tabs", [.. choices.Select(preset => new Chip(L.PresetName(preset), tabs.Has(preset)))]);
            if (clicked >= 0 && tabs.Toggle(choices[clicked]))
                save();
        }

        ui.Note(L.SetupTabsNote);
    }

    private void DrawWriting()
    {
        using (ui.BeginCard(FontAwesomeIcon.PenNib, L.InputHeading))
        {
            ui.Toggle(
                L.UseWritingWindow, configuration.UseWritingWindow, v => configuration.UseWritingWindow = v,
                L.UseWritingWindowHint);
            ui.Toggle(L.KeepInputFocus, configuration.KeepInputFocus, v => configuration.KeepInputFocus = v);
        }

        settings.Content.DrawMessenger(ui);
    }

    private void DrawMentions()
    {
        settings.Content.DrawOwnName(ui);
        settings.Content.DrawSound(ui);
    }

    private void DrawDone()
    {
        using var card = ui.BeginCard(FontAwesomeIcon.Terminal, L.CommandsHeading);
        ui.Keys(L.CommandChat, L.CommandChatHint, "/rpchat");
        ui.Keys(L.AllSettings, null, "/rpconfig");
        ui.Keys(L.CommandSnoop, null, "/rpsnoop");
        ui.Note(L.SetupDoneNote);
    }

    // ---- Fußzeile ----

    /// <summary>Links beenden, in der Mitte die Schritte, rechts zurück und weiter.</summary>
    private void DrawFooter(Vector2 min, float width)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var next = AtEnd ? L.SetupFinish : L.SetupNext;
        var height = SettingsUi.ButtonSize(next).Y;
        var y = min.Y + FooterHeight * scale - height;

        ImGui.SetCursorPos(new Vector2(min.X, y));
        if (AtEnd)
        {
            if (ui.Button(L.AllSettings, FontAwesomeIcon.Cog))
            {
                Close();
                settings.Open();
            }
        }
        else
        {
            if (ui.Button(L.SetupSkip))
                Close();
            if (ImGui.IsItemHovered())
                Theme.Tooltip(L.SetupSkipHint);
        }

        DrawDots(new Vector2(min.X + width / 2, y + height / 2));

        // "Weiter" bleibt immer am selben Fleck, damit man sich durchklicken kann.
        var x = min.X + width - SettingsUi.ButtonSize(next).X;
        ImGui.SetCursorPos(new Vector2(x, y));
        if (ui.Button(next, strong: true))
        {
            if (AtEnd)
                Close();
            else
                Show(current + 1);
            return;
        }

        if (current == 0)
            return;

        ImGui.SetCursorPos(new Vector2(x - SettingsUi.ButtonSize(L.SetupBack).X - 8 * scale, y));
        if (ui.Button(L.SetupBack))
            Show(current - 1);
    }

    /// <summary>Ein Punkt je Schritt, der jetzige ist breiter; ein Klick führt dorthin.</summary>
    /// <param name="middle">Die Mitte der Reihe im Fenster.</param>
    private void DrawDots(Vector2 middle)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var step = 18 * scale;
        var side = new Vector2(step, 20 * scale);
        var draw = ImGui.GetWindowDrawList();
        var clicked = -1;

        for (var i = 0; i < steps.Length; i++)
        {
            using var id = ImRaii.PushId(i);
            ImGui.SetCursorPos(middle + new Vector2((i - steps.Length / 2f) * step, -side.Y / 2));
            if (ImGui.InvisibleButton("##dot", side))
                clicked = i;

            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                Theme.Tooltip(steps[i].Title());
            }

            var on = Motion.To(ImGui.GetID("on"), i == current);
            var done = Motion.To(ImGui.GetID("done"), i < current);
            var hover = Motion.To(ImGui.GetID("hover"), hovered);
            var radius = (3f + 0.8f * hover) * scale;
            var half = new Vector2(radius + 3.5f * scale * on, radius);
            var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
            var color = Vector4.Lerp(Theme.Muted with { W = 0.45f + 0.35f * hover }, Theme.Gold with { W = 0.75f }, done);
            draw.AddRectFilled(center - half, center + half, SettingsUi.Color(Vector4.Lerp(color, Theme.Accent, on)), radius);
        }

        if (clicked >= 0 && clicked != current)
            Show(clicked);
    }
}
