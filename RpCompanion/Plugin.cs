using Dalamud.Game.ClientState.Conditions;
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
    private const string SettingsCommand = "/rpconfig";

    // Von Dalamud vor dem Konstruktor befüllt.
    [PluginService] private static IDalamudPluginInterface PluginInterface { get; set; } = null!;
    [PluginService] private static ICommandManager CommandManager { get; set; } = null!;
    [PluginService] private static IChatGui ChatGui { get; set; } = null!;
    [PluginService] private static IPluginLog Log { get; set; } = null!;
    [PluginService] private static IFramework Framework { get; set; } = null!;
    [PluginService] private static IClientState ClientState { get; set; } = null!;
    [PluginService] private static IKeyState KeyState { get; set; } = null!;
    [PluginService] private static ITextureProvider TextureProvider { get; set; } = null!;
    [PluginService] private static ICondition Condition { get; set; } = null!;

    private readonly Configuration configuration;
    private readonly ChatLogService chatLog;
    private readonly ChatSender chatSender;
    private readonly NativeChatController nativeChat;
    private readonly WindowSystem windowSystem = new("RpCompanion");
    private readonly ChatWindow chatWindow;
    private readonly SettingsWindow settings;
    private readonly ChatFonts fonts;

    public Plugin()
    {
        configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        configuration.EnsureTabs();
        ApplyCutsceneSetting();

        chatLog = new ChatLogService(ChatGui, Log, configuration);

        chatSender = new ChatSender(Framework, ClientState, Log);
        fonts = new ChatFonts(PluginInterface.UiBuilder.FontAtlas);

        settings = new SettingsWindow(
            configuration,
            SaveConfiguration,
            TextureProvider,
            Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "images"));
        windowSystem.AddWindow(settings);

        chatWindow = new ChatWindow(
            chatLog, chatSender, configuration, SaveConfiguration, settings,
            fonts, () => ClientState.IsLoggedIn, IsInCutscene)
        {
            IsOpen = configuration.OpenChatWindowOnStart,
        };
        windowSystem.AddWindow(chatWindow);

        nativeChat = new NativeChatController(Framework, ClientState, KeyState, Log, chatWindow);

        CommandManager.AddHandler(ChatCommand, new CommandInfo(OnChatCommand)
        {
            HelpMessage = "Öffnet oder schließt das RP-Chatfenster.",
        });
        CommandManager.AddHandler(SettingsCommand, new CommandInfo((_, _) => settings.Toggle())
        {
            HelpMessage = "Öffnet die Einstellungen von RP Companion.",
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += chatWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += settings.Toggle;

        Log.Information("RP Companion geladen.");
    }

    public void Dispose()
    {
        // Umgekehrte Reihenfolge der Registrierung.
        PluginInterface.UiBuilder.OpenConfigUi -= settings.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= chatWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        CommandManager.RemoveHandler(SettingsCommand);
        CommandManager.RemoveHandler(ChatCommand);
        // Zuerst den Original-Chat zurückholen.
        nativeChat.Dispose();
        windowSystem.RemoveAllWindows();
        chatSender.Dispose();
        fonts.Dispose();
        chatLog.Dispose();
    }

    private void OnChatCommand(string command, string arguments) => chatWindow.Toggle();

    private void SaveConfiguration()
    {
        PluginInterface.SavePluginConfig(configuration);
        ApplyCutsceneSetting();
    }

    // Dalamud blendet Plugin-Fenster in Zwischensequenzen selbst aus. Damit der
    // Haken auch "sichtbar lassen" bedeuten kann, wird das dann abgeschaltet.
    private void ApplyCutsceneSetting() =>
        PluginInterface.UiBuilder.DisableCutsceneUiHide = !configuration.HideInCutscenes;

    private static bool IsInCutscene() =>
        Condition[ConditionFlag.OccupiedInCutSceneEvent]
        || Condition[ConditionFlag.WatchingCutscene]
        || Condition[ConditionFlag.WatchingCutscene78];
}
