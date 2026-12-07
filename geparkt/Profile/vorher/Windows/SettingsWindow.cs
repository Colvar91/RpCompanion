using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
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
        Roleplay,
        About,
    }

    private static readonly (Page Page, FontAwesomeIcon Icon, string Label)[] Pages =
    [
        (Page.General, FontAwesomeIcon.SlidersH, "Allgemein"),
        (Page.Display, FontAwesomeIcon.Palette, "Aussehen"),
        (Page.Tabs, FontAwesomeIcon.Comments, "Chat-Tabs"),
        (Page.Roleplay, FontAwesomeIcon.TheaterMasks, "Rollenspiel"),
        (Page.About, FontAwesomeIcon.InfoCircle, "Über"),
    ];

    private readonly Configuration configuration;
    private readonly Action saveConfiguration;
    private readonly ITextureProvider textures;
    private readonly string imageDirectory;
    private readonly ProfileStore profiles;
    private readonly CharacterService characters;
    private readonly ProfileEditorWindow profileEditor;
    private readonly TabsPage tabsPage;
    private readonly AnimatedBanner banner;

    private Page current = Page.General;

    public SettingsWindow(
        Configuration configuration,
        Action saveConfiguration,
        ITextureProvider textures,
        string imageDirectory,
        ProfileStore profiles,
        CharacterService characters,
        ProfileEditorWindow profileEditor)
        : base("RP Companion – Einstellungen###RpCompanionSettings")
    {
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
        this.textures = textures;
        this.imageDirectory = imageDirectory;
        this.profiles = profiles;
        this.characters = characters;
        this.profileEditor = profileEditor;
        tabsPage = new TabsPage(configuration, saveConfiguration);
        banner = new AnimatedBanner(textures, imageDirectory);

        Size = new Vector2(760, 600);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(640, 440),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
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
        DrawBanner();

        using (var sidebar = ImRaii.Child("##sidebar", new Vector2(150 * ImGuiHelpers.GlobalScale, 0), true))
        {
            if (sidebar.Success)
                DrawSidebar();
        }

        ImGui.SameLine();

        using var content = ImRaii.Child($"##page{current}", Vector2.Zero, true);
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
            case Page.Roleplay:
                DrawRoleplay();
                break;
            case Page.About:
                DrawAbout();
                break;
        }
    }

    private void DrawBanner()
    {
        // Auf Fensterbreite, aber nie größer als das Original.
        var available = ImGui.GetContentRegionAvail().X;
        var width = Math.Min(available, AnimatedBanner.Width * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (available - width) / 2);
        banner.Draw(width, configuration.AnimateBanner);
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
            ImGui.TextUnformatted(label);
            ImGui.SetCursorPos(next);
        }
    }

    private void DrawGeneral()
    {
        Theme.Heading("Chatfenster");

        Toggle("Beim Start öffnen", configuration.OpenChatWindowOnStart, v => configuration.OpenChatWindowOnStart = v);
        Toggle("Original-Chat des Spiels ausblenden", configuration.ReplaceNativeChat, v => configuration.ReplaceNativeChat = v);
        Toggle("Fenster sperren (kein Verschieben oder Größenändern)", configuration.LockWindow, v => configuration.LockWindow = v);

        Theme.Heading("Verlauf");

        var limit = configuration.MaxChatMessages;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.SliderInt("Nachrichten im Speicher", ref limit, 100, 2000))
            configuration.MaxChatMessages = limit;
        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        Hint("Der Verlauf wird nicht dauerhaft gespeichert.");
    }

    private void DrawDisplay()
    {
        Theme.Heading("Darstellung");

        var opacity = configuration.WindowOpacity * 100f;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14);
        if (ImGui.SliderFloat("Deckkraft des Chatfensters", ref opacity, 0f, 100f, "%.0f %%"))
            configuration.WindowOpacity = opacity / 100f;
        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        Toggle("Zeitstempel anzeigen", configuration.ShowTimestamps, v => configuration.ShowTimestamps = v);
        Toggle("Banner animieren", configuration.AnimateBanner, v => configuration.AnimateBanner = v);
        Hint("Die Schriftgröße stellst du je Tab unter \"Chat-Tabs\" ein.");

        Theme.Heading("RP-Farben");
        ImGui.TextColored(ChatColors.Emote, "Aria lächelt. ");
        ImGui.SameLine(0, 0);
        ImGui.TextColored(ChatColors.Speech, "\"Schön, dich zu sehen.\"");
        ImGui.TextColored(ChatColors.Speech, "Bis später! ");
        ImGui.SameLine(0, 0);
        ImGui.TextColored(ChatColors.Emote, "*winkt*");
    }

    private void DrawRoleplay()
    {
        Theme.Heading("Profile");

        var active = profiles.ActiveFor(characters.Own);
        if (active is null)
        {
            ImGui.TextDisabled("Für diesen Charakter ist kein Profil aktiv.");
        }
        else
        {
            ImGui.TextUnformatted($"Aktiv: {(active.DisplayName.Length > 0 ? active.DisplayName : active.ProfileName)}");
            ImGui.TextColored(ProfileUi.StatusColor(active.Status), ProfileUi.StatusLabel(active.Status));
        }

        if (ImGui.Button("Profile bearbeiten"))
            profileEditor.IsOpen = true;

        Theme.Heading("Im Spiel");

        Toggle("RP-Namen im Chat anzeigen", configuration.ShowRpNames, v => configuration.ShowRpNames = v);
        Toggle("Zielkarte beim Anvisieren anzeigen", configuration.ShowTargetCard, v => configuration.ShowTargetCard = v);
        Hint("Profile anderer Spieler sind erst mit dem Netzwerk-Sync sichtbar.");
    }

    private void DrawAbout()
    {
        var icon = textures.GetFromFile(Path.Combine(imageDirectory, "icon.png")).GetWrapOrDefault();
        if (icon is not null)
            ImGui.Image(icon.Handle, new Vector2(96, 96) * ImGuiHelpers.GlobalScale);

        ImGui.TextUnformatted($"RP Companion {typeof(Plugin).Assembly.GetName().Version}");

        Theme.Heading("Befehle");
        Command("/rpchat", "Chatfenster öffnen oder schließen");
        Command("/rpconfig", "Diese Einstellungen");
        Command("/rpprofil", "Eigene RP-Profile bearbeiten");
        Command("/rpziel", "Karte und Notiz zum anvisierten Spieler");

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
        ProfileUi.Wrapped(text);
    }
}
