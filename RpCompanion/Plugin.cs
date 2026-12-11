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
    [PluginService] private static IAddonLifecycle AddonLifecycle { get; set; } = null!;
    [PluginService] private static IGameConfig GameConfig { get; set; } = null!;

    private readonly Configuration configuration;
    private readonly CommandInfo chatCommandInfo;
    private readonly CommandInfo settingsCommandInfo;
    private readonly ChatLogService chatLog;
    private readonly ChatSender chatSender;
    private readonly NativeChatController nativeChat;
    private readonly TellRequestWatcher tellRequests;
    private readonly WindowSystem windowSystem = new("RpCompanion");
    private readonly ChatWindow chatWindow;
    private readonly TooltipMover tooltipMover;
    private readonly SettingsWindow settings;
    private readonly ChatFonts fonts;

    private readonly NameMask nameMask;

    // Während eines Ladebildschirms kennt die Objekttabelle den eigenen Charakter nicht.
    private (string Name, string World)? ownCharacter;

    public Plugin()
    {
        configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        ApplyLanguage();
        configuration.EnsureTabs();
        ChatColors.Chosen = configuration.Colors;

        var archive = new ChatArchive(Path.Combine(PluginInterface.ConfigDirectory.FullName, "logs"), Log);
        chatLog = new ChatLogService(ChatGui, Log, configuration, OwnCharacter, archive);
        ForgetSavedHistory();

        chatSender = new ChatSender(Framework, ClientState, Log);
        chatLog.Received += chatSender.OnReceived;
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
        nameMask = new NameMask(() => L.PseudonymWord);
        var chatMenu = new ChatMenu(chatActions, items, scene, nameMask);


        var chatAreas = new ChatScreenAreas();
        tooltipMover = new TooltipMover(AddonLifecycle, GameConfig, chatAreas);

        chatWindow = new ChatWindow(
            chatLog, chatSender, configuration, SaveConfiguration, settings,
            fonts, itemTooltip, chatMenu, chatActions, scene, nameMask, () => ClientState.IsLoggedIn, IsInCutscene, chatAreas)
        {
            // Ohne Fenster säße man ohne Chat da; schließen geht über das Menü und /rpchat.
            IsOpen = true,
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
        Framework.Update += OnFrameworkUpdate;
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
        Framework.Update -= OnFrameworkUpdate;
        ClientState.Logout -= OnLogout;
        CommandManager.RemoveHandler(SettingsCommand);
        CommandManager.RemoveHandler(ChatCommand);
        tellRequests.Dispose();
        tooltipMover.Dispose();
        // Zuerst den Original-Chat zurückholen.
        nativeChat.Dispose();
        windowSystem.RemoveAllWindows();
        chatLog.Received -= chatSender.OnReceived;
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

    private void OnFrameworkUpdate(IFramework framework)
    {
        // Der eigene Name bleibt auch mit verborgenen Namen sichtbar.
        nameMask.OwnName = OwnCharacter()?.Name;
    }

    /// <summary>
    /// Bis Version 0.5.3 wurde der Verlauf für den Neustart gesichert. Die Funktion gibt es
    /// nicht mehr; was davon noch auf dem Rechner liegt, samt Flüstern, wird gelöscht.
    /// </summary>
    private static void ForgetSavedHistory()
    {
        var folder = Path.Combine(PluginInterface.ConfigDirectory.FullName, "history");
        try
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "Alter gesicherter Verlauf konnte nicht gelöscht werden.");
        }
    }

    private void SaveConfiguration()
    {
        PluginInterface.SavePluginConfig(configuration);
        ApplyLanguage();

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
