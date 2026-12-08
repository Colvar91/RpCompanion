using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;
using RpCompanion.Models;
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
    [PluginService] private static IDataManager DataManager { get; set; } = null!;
    [PluginService] private static IObjectTable ObjectTable { get; set; } = null!;
    [PluginService] private static ITargetManager TargetManager { get; set; } = null!;
    [PluginService] private static IGameGui GameGui { get; set; } = null!;
    [PluginService] private static IGameInteropProvider GameInterop { get; set; } = null!;

    private readonly Configuration configuration;
    private readonly CommandInfo chatCommandInfo;
    private readonly CommandInfo settingsCommandInfo;
    private readonly ChatLogService chatLog;
    private readonly ChatSender chatSender;
    private readonly NativeChatController nativeChat;
    private readonly TellRequestWatcher tellRequests;
    private readonly WindowSystem windowSystem = new("RpCompanion");
    private readonly ChatWindow chatWindow;
    private readonly SettingsWindow settings;
    private readonly ChatFonts fonts;

    // Während eines Ladebildschirms kennt die Objekttabelle den eigenen Charakter nicht.
    private (string Name, string World)? ownCharacter;

    public Plugin()
    {
        configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        ApplyLanguage();
        configuration.EnsureTabs();
        ChatColors.Chosen = configuration.Colors;
        ApplyCutsceneSetting();
        ScreenClamp.Enabled = configuration.ClampToScreen;

        var archive = new ChatArchive(Path.Combine(PluginInterface.ConfigDirectory.FullName, "logs"), Log);
        chatLog = new ChatLogService(ChatGui, Log, configuration, OwnCharacter, archive);

        chatSender = new ChatSender(Framework, ClientState, Log);
        fonts = new ChatFonts(PluginInterface.UiBuilder.FontAtlas);

        settings = new SettingsWindow(
            configuration,
            SaveConfiguration,
            TextureProvider,
            Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "images"),
            archive);
        windowSystem.AddWindow(settings);

        var items = new ItemInfoService(DataManager, Log);
        var itemTooltip = new ItemTooltip(items, TextureProvider);
        var chatActions = new ChatActions(Framework, ObjectTable, TargetManager, GameGui, chatSender, Log);
        var scene = new Scene();
        var chatMenu = new ChatMenu(chatActions, items, scene);

        chatWindow = new ChatWindow(
            chatLog, chatSender, configuration, SaveConfiguration, settings,
            fonts, itemTooltip, chatMenu, chatActions, scene, () => ClientState.IsLoggedIn, IsInCutscene)
        {
            IsOpen = configuration.OpenChatWindowOnStart,
        };
        windowSystem.AddWindow(chatWindow);
        windowSystem.AddWindow(chatWindow.Editor);

        nativeChat = new NativeChatController(Framework, ClientState, KeyState, Log, chatWindow);
        tellRequests = new TellRequestWatcher(GameInterop, Log, chatWindow.RequestWhisper);

        chatCommandInfo = new CommandInfo(OnChatCommand) { HelpMessage = L.CommandChat };
        settingsCommandInfo = new CommandInfo((_, _) => settings.Toggle()) { HelpMessage = L.HelpSettings };
        CommandManager.AddHandler(ChatCommand, chatCommandInfo);
        CommandManager.AddHandler(SettingsCommand, settingsCommandInfo);

        ClientState.Logout += OnLogout;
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
        ClientState.Logout -= OnLogout;
        CommandManager.RemoveHandler(SettingsCommand);
        CommandManager.RemoveHandler(ChatCommand);
        tellRequests.Dispose();
        // Zuerst den Original-Chat zurückholen.
        nativeChat.Dispose();
        windowSystem.RemoveAllWindows();
        chatSender.Dispose();
        fonts.Dispose();
        chatLog.Dispose();
    }

    private void OnChatCommand(string command, string arguments) => chatWindow.Toggle();

    // Beim Charakterwechsel soll der nächste weder Verlauf noch Eingaben sehen.
    private void OnLogout(int type, int code)
    {
        chatSender.Reset();
        chatLog.Clear();
        chatWindow.ResetSession();
        ownCharacter = null;
    }

    private void SaveConfiguration()
    {
        PluginInterface.SavePluginConfig(configuration);
        ApplyCutsceneSetting();
        ApplyLanguage();
        ScreenClamp.Enabled = configuration.ClampToScreen;

        chatCommandInfo.HelpMessage = L.CommandChat;
        settingsCommandInfo.HelpMessage = L.HelpSettings;
    }

    private void ApplyLanguage() =>
        L.Current = configuration.Language != UiLanguage.Auto
            ? configuration.Language
            : ClientState.ClientLanguage switch
            {
                ClientLanguage.German => UiLanguage.German,
                ClientLanguage.French => UiLanguage.French,
                ClientLanguage.Japanese => UiLanguage.Japanese,
                _ => UiLanguage.English,
            };

    // Dalamud blendet Plugin-Fenster in Zwischensequenzen selbst aus. Damit der
    // Haken auch "sichtbar lassen" bedeuten kann, wird das dann abgeschaltet.
    private void ApplyCutsceneSetting() =>
        PluginInterface.UiBuilder.DisableCutsceneUiHide = !configuration.HideInCutscenes;

    private (string Name, string World)? OwnCharacter()
    {
        if (ObjectTable.LocalPlayer is { } me)
            ownCharacter = (me.Name.TextValue, me.HomeWorld.ValueNullable?.Name.ExtractText() ?? string.Empty);

        return ownCharacter;
    }

    private static bool IsInCutscene() =>
        Condition[ConditionFlag.OccupiedInCutSceneEvent]
        || Condition[ConditionFlag.WatchingCutscene]
        || Condition[ConditionFlag.WatchingCutscene78];
}
