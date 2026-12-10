using System.Numerics;
using Dalamud.Bindings.ImGui;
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
    private const string DebugCommand = "/rpdebug";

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
    private readonly NativeWindows nativeWindows;
    private readonly WindowOcclusion occlusion;
    private readonly SettingsWindow settings;
    private readonly ChatFonts fonts;

    private readonly ChatHistoryStore history;
    private readonly NameMask nameMask;

    // Für wen der Verlauf gerade geführt wird; null, solange niemand eingeloggt ist.
    private string? historyOwner;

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
        history = new ChatHistoryStore(
            Path.Combine(PluginInterface.ConfigDirectory.FullName, "history"), Log, () => configuration.RestoreHistory);
        chatLog = new ChatLogService(ChatGui, Log, configuration, OwnCharacter, archive, history);

        chatSender = new ChatSender(Framework, ClientState, Log);
        chatLog.Received += chatSender.OnReceived;
        fonts = new ChatFonts(PluginInterface.UiBuilder.FontAtlas);

        settings = new SettingsWindow(
            configuration,
            SaveConfiguration,
            TextureProvider,
            Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "images"),
            archive,
            history);
        windowSystem.AddWindow(settings);

        var items = new ItemInfoService(DataManager, Log);
        var itemTooltip = new ItemTooltip(items, TextureProvider);
        var chatActions = new ChatActions(Framework, ObjectTable, TargetManager, GameGui, chatSender, Log);
        var scene = new Scene();
        nameMask = new NameMask(() => L.PseudonymWord);
        var chatMenu = new ChatMenu(chatActions, items, scene, nameMask);

        nativeWindows = new NativeWindows(Framework);
        occlusion = new WindowOcclusion(nativeWindows, configuration);

        chatWindow = new ChatWindow(
            chatLog, chatSender, configuration, SaveConfiguration, settings,
            fonts, itemTooltip, chatMenu, chatActions, scene, nameMask, () => ClientState.IsLoggedIn, IsInCutscene, occlusion)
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
        CommandManager.AddHandler(DebugCommand, new CommandInfo((_, _) => nativeWindows.Diagnose = !nativeWindows.Diagnose)
        {
            HelpMessage = "Zeigt, welche Fenster des Spiels über dem Chat liegen.",
            ShowInHelp = false,
        });

        ClientState.Logout += OnLogout;
        Framework.Update += OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw += DrawUi;
        PluginInterface.UiBuilder.OpenMainUi += chatWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += settings.Toggle;

        Log.Information("RP Companion geladen.");
    }

    public void Dispose()
    {
        // Umgekehrte Reihenfolge der Registrierung.
        PluginInterface.UiBuilder.OpenConfigUi -= settings.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= chatWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= DrawUi;
        Framework.Update -= OnFrameworkUpdate;
        ClientState.Logout -= OnLogout;
        CommandManager.RemoveHandler(DebugCommand);
        CommandManager.RemoveHandler(SettingsCommand);
        CommandManager.RemoveHandler(ChatCommand);
        tellRequests.Dispose();
        // Zuerst den Original-Chat zurückholen.
        nativeChat.Dispose();
        nativeWindows.Dispose();
        windowSystem.RemoveAllWindows();
        chatLog.Received -= chatSender.OnReceived;
        chatSender.Dispose();
        fonts.Dispose();
        // Beim Entladen (auch bei jedem Update des Plugins) nichts verlieren.
        SaveHistory();
        chatLog.Dispose();
    }

    private void OnChatCommand(string command, string arguments) => chatWindow.Toggle();

    // Beim Charakterwechsel soll der nächste weder Verlauf noch Eingaben sehen.
    private void OnLogout(int type, int code)
    {
        SaveHistory();
        historyOwner = null;
        chatSender.Reset();
        chatLog.Clear();
        chatWindow.ResetSession();
        ownCharacter = null;
    }

    /// <summary>
    /// Holt nach dem Einloggen den Verlauf zurück, sobald der Charakter bekannt ist, und
    /// sichert danach regelmäßig.
    /// </summary>
    private void OnFrameworkUpdate(IFramework framework)
    {
        // Der eigene Name bleibt auch mit verborgenen Namen sichtbar.
        nameMask.OwnName = OwnCharacter()?.Name;

        if (!configuration.RestoreHistory || !ClientState.IsLoggedIn || OwnCharacter() is not { } me)
            return;

        var owner = $"{me.Name} {me.World}";
        if (owner == historyOwner)
        {
            chatLog.SaveIfDue(owner);
            return;
        }

        historyOwner = owner;
        chatLog.Restore(owner);
    }

    private void SaveHistory()
    {
        if (configuration.RestoreHistory && historyOwner is not null)
            chatLog.SaveNow(historyOwner);
    }

    private void DrawUi()
    {
        windowSystem.Draw();

        // Spielfenster liegen über dem Chat und dem Schreibfenster.
        occlusion.Apply(chatWindow.WindowName, chatWindow.Editor.WindowName);

        if (nativeWindows.Diagnose)
            DrawDiagnosis();
    }

    // Messhilfe (/rpdebug): zeigt, welche Fenster des Spiels erkannt werden und wie sie zählen.
    private void DrawDiagnosis()
    {
        var draw = ImGui.GetForegroundDrawList();
        var origin = ImGui.GetMainViewport().Pos;

        foreach (var window in nativeWindows.Everything.OrderBy(window => window.Layer))
        {
            var area = window.Area;
            var color = window.Counts ? 0xff40ff40u : 0x60ffffffu;
            draw.AddRect(origin + new Vector2(area.Left, area.Top), origin + new Vector2(area.Right, area.Bottom), color);
            draw.AddText(
                origin + new Vector2(area.Left + 3, area.Top + 2), color,
                $"{window.Name} E{window.Layer}{(window.Counts ? string.Empty : " (" + window.Reason + ")")}");
        }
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
