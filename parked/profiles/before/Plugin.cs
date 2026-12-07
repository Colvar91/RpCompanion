using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using RpCompanion.Services;
using RpCompanion.Windows;

namespace RpCompanion;

/// <summary>
/// Einstiegspunkt. Verdrahtet Dalamud-Services, eigene Services und Fenster
/// und räumt beim Entladen alles wieder ab. Enthält bewusst keine Fachlogik.
/// </summary>
public sealed class Plugin : IDalamudPlugin
{
    private const string ChatCommand = "/rpchat";
    private const string ProfileCommand = "/rpprofil";
    private const string TargetCommand = "/rpziel";
    private const string SettingsCommand = "/rpconfig";

    // Von Dalamud vor dem Konstruktor befüllt.
    [PluginService] private static IDalamudPluginInterface PluginInterface { get; set; } = null!;
    [PluginService] private static ICommandManager CommandManager { get; set; } = null!;
    [PluginService] private static IChatGui ChatGui { get; set; } = null!;
    [PluginService] private static IPluginLog Log { get; set; } = null!;
    [PluginService] private static IFramework Framework { get; set; } = null!;
    [PluginService] private static IClientState ClientState { get; set; } = null!;
    [PluginService] private static IKeyState KeyState { get; set; } = null!;
    [PluginService] private static IPlayerState PlayerState { get; set; } = null!;
    [PluginService] private static ITargetManager TargetManager { get; set; } = null!;
    [PluginService] private static ITextureProvider TextureProvider { get; set; } = null!;

    private readonly Configuration configuration;
    private readonly ChatLogService chatLog;
    private readonly ChatSender chatSender;
    private readonly NativeChatController nativeChat;
    private readonly WindowSystem windowSystem = new("RpCompanion");
    private readonly ChatWindow chatWindow;
    private readonly SettingsWindow settings;
    private readonly ProfileStore profiles;
    private readonly CharacterService characters;
    private readonly ProfileEditorWindow profileEditor;
    private readonly TargetCardWindow targetCard;
    private readonly ChatFonts fonts;

    public Plugin()
    {
        configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        configuration.EnsureTabs();

        chatLog = new ChatLogService(ChatGui, Log, configuration);

        chatSender = new ChatSender(Framework, ClientState, Log);
        fonts = new ChatFonts(PluginInterface.UiBuilder.FontAtlas);

        profiles = new ProfileStore(PluginInterface.ConfigDirectory.FullName, (ex, text) => Log.Error(ex, text));
        characters = new CharacterService(Framework, PlayerState, TargetManager);

        var profileViewer = new ProfileViewWindow();
        profileEditor = new ProfileEditorWindow(profiles, characters, profileViewer);
        targetCard = new TargetCardWindow(profiles, characters, configuration, profileViewer);
        windowSystem.AddWindow(profileViewer);
        windowSystem.AddWindow(profileEditor);
        windowSystem.AddWindow(targetCard);

        settings = new SettingsWindow(
            configuration,
            SaveConfiguration,
            TextureProvider,
            Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "images"),
            profiles,
            characters,
            profileEditor);
        windowSystem.AddWindow(settings);

        chatWindow = new ChatWindow(
            chatLog, chatSender, configuration, SaveConfiguration, settings,
            profiles, characters, profileEditor, targetCard, fonts)
        {
            IsOpen = configuration.OpenChatWindowOnStart,
        };
        windowSystem.AddWindow(chatWindow);

        nativeChat = new NativeChatController(Framework, ClientState, KeyState, Log, chatWindow);

        CommandManager.AddHandler(ChatCommand, new CommandInfo(OnChatCommand)
        {
            HelpMessage = "Öffnet oder schließt das RP-Chatfenster.",
        });
        CommandManager.AddHandler(ProfileCommand, new CommandInfo((_, _) => profileEditor.Toggle())
        {
            HelpMessage = "Öffnet den Editor für deine RP-Profile.",
        });
        CommandManager.AddHandler(TargetCommand, new CommandInfo(OnTargetCommand)
        {
            HelpMessage = "Zeigt die Karte zum anvisierten Spieler, auch für Notizen.",
        });
        CommandManager.AddHandler(SettingsCommand, new CommandInfo((_, _) => settings.Toggle())
        {
            HelpMessage = "Öffnet die Einstellungen von RP Companion.",
        });

        PluginInterface.UiBuilder.Draw += OnDraw;
        PluginInterface.UiBuilder.OpenMainUi += chatWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += settings.Toggle;

        Log.Information("RP Companion geladen.");
    }

    public void Dispose()
    {
        // Umgekehrte Reihenfolge der Registrierung.
        PluginInterface.UiBuilder.OpenConfigUi -= settings.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= chatWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= OnDraw;
        CommandManager.RemoveHandler(SettingsCommand);
        CommandManager.RemoveHandler(TargetCommand);
        CommandManager.RemoveHandler(ProfileCommand);
        CommandManager.RemoveHandler(ChatCommand);
        // Zuerst den Original-Chat zurückholen.
        nativeChat.Dispose();
        windowSystem.RemoveAllWindows();
        characters.Dispose();
        profiles.Dispose();
        chatSender.Dispose();
        fonts.Dispose();
        chatLog.Dispose();
    }

    private void OnChatCommand(string command, string arguments) => chatWindow.Toggle();

    private void OnTargetCommand(string command, string arguments)
    {
        if (!targetCard.ShowForTarget())
            ChatGui.PrintError("Visiere zuerst einen Spieler an.");
    }

    private void OnDraw()
    {
        windowSystem.Draw();

        // Im selben Thread wie die Änderungen, also ohne Sperren sicher.
        profiles.FlushIfDue();
    }

    private void SaveConfiguration() => PluginInterface.SavePluginConfig(configuration);
}
