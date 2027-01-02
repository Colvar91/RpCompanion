using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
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
    private const string SnoopCommand = "/rpsnoop";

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
    [PluginService] private static IPartyList PartyList { get; set; } = null!;
    [PluginService] private static IPlayerState PlayerState { get; set; } = null!;
    [PluginService] private static ISeStringEvaluator TextEvaluator { get; set; } = null!;

    private readonly Configuration configuration;
    private readonly CommandInfo chatCommandInfo;
    private readonly CommandInfo settingsCommandInfo;
    private readonly CommandInfo snoopCommandInfo;
    private readonly ChatLogService chatLog;
    private readonly ChatSender chatSender;
    private readonly NativeChatController nativeChat;
    private readonly CopyShortcut copyShortcut;
    private readonly TellRequestWatcher tellRequests;
    private readonly PersonIds personIds;
    private readonly NamePlaceholder namePlaceholder;
    private readonly WindowSystem windowSystem = new("RpCompanion");
    private readonly ChatWindow chatWindow;
    private readonly SnooperWindow snooperWindow;
    private readonly Snooper snooper = new();
    private readonly GroupWatcher groupWatcher;
    private readonly TooltipMover tooltipMover;
    private readonly SettingsWindow settings;
    private readonly SetupWindow setup;
    private readonly ChatFonts fonts;
    private readonly ItemInfoService items;
    private readonly RangeCircle rangeCircle;
    private readonly WhisperWindows whisperWindows;
    private readonly WindowTitleFont titleFont;

    private readonly NameMask nameMask;
    private readonly Spelling spelling;
    private readonly CharacterSettingsStore characterSettings;

    // Aus dem Framework-Update; die Einstellungen wechseln erst vor dem nächsten Zeichnen, damit
    // kein Fenster mittendrin andere bekommt.
    private volatile LoggedInCharacter? loggedIn;

    private sealed record LoggedInCharacter(ulong ContentId, string Name, string World);

    private readonly SessionKeeper sessionKeeper;

    // Der Chat von vor einem Update, bis feststeht, dass noch derselbe Charakter angemeldet ist.
    private SessionSnapshot? earlier;

    // Während eines Ladebildschirms kennt die Objekttabelle den eigenen Charakter nicht.
    private (string Name, string World)? ownCharacter;

    public Plugin()
    {
        configuration = PluginInterface.GetPluginConfig() as Configuration ?? Configuration.ForFirstStart();
        ApplyLanguage();
        configuration.KeepFontOfDyslexiaMode();
        configuration.EnsureTabs();
        ShareAppearance();
        FieldCallback.Failed = ex => Log.Error(ex, "Fehler in einem Textfeld, abgefangen.");
        characterSettings = new CharacterSettingsStore(configuration);
        characterSettings.Switched += OnSettingsSwitched;
        characterSettings.Named += SaveConfiguration;

        var archive = new ChatArchive(Path.Combine(PluginInterface.ConfigDirectory.FullName, "logs"), Log);
        earlier = SessionMemory.Take(Log);
        chatLog = new ChatLogService(
            ChatGui, Log, configuration, OwnCharacter, archive, new SpeakerDistance(ObjectTable).Of, earlier?.LastId ?? 0);
        ForgetSavedHistory();

        var completionData = new CompletionData(DataManager, CommandManager, TextEvaluator, Log);
        completionData.Preload();
        spelling = new Spelling(
            configuration, SaveConfiguration, Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "words", "deutsch.bin"),
            () => completionData.Phrases, () => nameMask?.OwnName, Log);
        chatLog.Received += spelling.Hear;
        chatSender = new ChatSender(
            Framework, ClientState, Log, () => completionData.Phrases,
            () => configuration.ContinuationMark, () => configuration.PartPauseSeconds);
        chatLog.Received += chatSender.OnReceived;
        chatLog.IsOwnEcho = chatSender.IsOwnEcho;
        var fontFiles = new FontFiles(Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "fonts"));
        fonts = new ChatFonts(
            PluginInterface.UiBuilder,
            DataManager,
            Log,
            fontFiles,
            configuration.ChosenFont,
            () => configuration.Tabs.Select(tab => tab.FontSize),
            configuration.ReadsEasily);

        // Nur wo auch der Chat zu sehen ist.
        rangeCircle = new RangeCircle(
            ObjectTable, GameGui, configuration, () => ClientState.IsLoggedIn && !IsInCutscene() && !ClientState.IsGPosing);
        var rangeControls = new ChatRangeControls(configuration, SaveConfiguration, rangeCircle);

        var images = Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "images");
        settings = new SettingsWindow(
            configuration,
            SaveConfiguration,
            TextureProvider,
            images,
            archive,
            characterSettings,
            fonts,
            PluginInterface.UiBuilder,
            Log,
            fontFiles,
            () => loggedIn?.Name,
            rangeControls);
        windowSystem.AddWindow(settings);

        setup = new SetupWindow(
            configuration, SaveConfiguration, settings, TextureProvider, images, fonts, PluginInterface.UiBuilder, Log, fontFiles);
        windowSystem.AddWindow(setup);
        settings.Content.OpenSetup = () =>
        {
            settings.IsOpen = false;
            setup.Open();
        };

        items = new ItemInfoService(DataManager, Log);
        items.Preload();
        var itemTooltip = new ItemTooltip(items, TextureProvider);
        personIds = new PersonIds(ChatGui, GameInterop, PlayerState, Log);
        namePlaceholder = new NamePlaceholder(GameInterop, Log);
        var chatActions = new ChatActions(
            Framework, ObjectTable, TargetManager, GameGui, chatSender, personIds, namePlaceholder, Log);
        nameMask = new NameMask(() => L.PseudonymWord);

        // Was jedes Fenster für sich braucht, das Nachrichten zeigt oder schreiben lässt.
        var written = new InputHistory();
        var selection = new HistorySelection();
        var readMentions = new ReadMentions(() => PluginInterface.UiBuilder.ShouldUseReducedMotion);
        ChatMenu NewMenu(ChatInputBar input) => new(chatActions, items, nameMask, configuration, input);
        HistoryPane NewHistory(ChatInputBar input, bool inWhisperWindow) => new(
            configuration, fonts, itemTooltip, new MessageClicks(NewMenu(input), chatActions), nameMask, selection,
            readMentions)
        {
            InWhisperWindow = inWhisperWindow,
        };
        InputCompletion NewCompletion() =>
            completionData.CreateCompletion(() => configuration.ShowCommandHelp, () => spelling.Checker);
        ChatInputBar NewInput(bool inWhisperWindow) => new(
            chatSender, SaveConfiguration, NewCompletion(), written)
        {
            DisplayName = nameMask.Name,
            InWhisperWindow = inWhisperWindow,
        };

        var chatAreas = new ChatScreenAreas();
        tooltipMover = new TooltipMover(AddonLifecycle, GameConfig, chatAreas);

        titleFont = new WindowTitleFont(PluginInterface.UiBuilder);
        var chatInput = NewInput(inWhisperWindow: false);
        chatWindow = new ChatWindow(
            chatLog, configuration, SaveConfiguration, settings, fonts, titleFont,
            NewHistory(chatInput, inWhisperWindow: false), chatInput, nameMask, NewCompletion(), () => ClientState.IsLoggedIn, IsInCutscene, IsBusy, chatAreas, rangeControls)
        {
            // Ohne Fenster säße man ohne Chat da; schließen geht über das Menü und /rpchat.
            IsOpen = true,
        };
        windowSystem.AddWindow(chatWindow);
        windowSystem.AddWindow(chatWindow.Editor);

        // Nach dem Chat angemeldet: So kennt er dessen Lage schon aus demselben Bild.
        snooperWindow = new SnooperWindow(
            chatWindow, chatLog, configuration, SaveConfiguration, snooper, nameMask, fonts, itemTooltip,
            TargetedPlayer, chatAreas,
            new MessageClicks(NewMenu(chatInput), chatActions),
            selection);
        windowSystem.AddWindow(snooperWindow);
        chatWindow.SnooperOpen = () => snooperWindow.IsOpen;
        chatWindow.ToggleSnooper = () => snooperWindow.Toggle();

        var noviceNetwork = new NoviceNetwork(Framework, PlayerState, Log);
        chatWindow.NoviceButton = () => noviceNetwork.Button;
        chatWindow.ClickNoviceButton = noviceNetwork.Click;

        var persons = new PersonLookup(ObjectTable);
        whisperWindows = new WhisperWindows(chatWindow, number =>
        {
            var input = NewInput(inWhisperWindow: true);
            var window = new WhisperWindow(
                number, chatWindow, chatLog, configuration, NewHistory(input, inWhisperWindow: true), input,
                NewMenu(input), fonts, titleFont, nameMask, chatAreas, persons.Describe, () => PluginInterface.UiBuilder.ShouldUseReducedMotion);
            windowSystem.AddWindow(window);
            return window;
        });
        chatWindow.FocusedWhisper = () => whisperWindows.FocusedInput;
        chatWindow.WhisperInput = conversation => whisperWindows.InputOf(conversation);

        sessionKeeper = new SessionKeeper(
            chatLog, chatSender, chatWindow, whisperWindows, readMentions, written, nameMask, snooper, personIds);

        groupWatcher = new GroupWatcher(ClientState, Framework, PartyList, PlayerState, Condition, chatLog, Log);

        nativeChat = new NativeChatController(Framework, ClientState, KeyState, Log, chatWindow);
        copyShortcut = new CopyShortcut(Framework, KeyState, () => selection.IsShown, selection.RequestCopy);
        tellRequests = new TellRequestWatcher(GameInterop, Log, chatWindow.RequestWhisper);

        chatCommandInfo = new CommandInfo(OnChatCommand) { HelpMessage = L.CommandChat };
        settingsCommandInfo = new CommandInfo((_, _) => settings.Toggle()) { HelpMessage = L.HelpSettings };
        snoopCommandInfo = new CommandInfo((_, _) => snooperWindow.Toggle()) { HelpMessage = L.CommandSnoop };
        CommandManager.AddHandler(ChatCommand, chatCommandInfo);
        CommandManager.AddHandler(SettingsCommand, settingsCommandInfo);
        CommandManager.AddHandler(SnoopCommand, snoopCommandInfo);

        ClientState.Logout += OnLogout;
        Framework.Update += OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw += DrawWindows;
        PluginInterface.UiBuilder.OpenMainUi += chatWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += settings.Toggle;

        Log.Information("RP Companion geladen.");
    }

    public void Dispose()
    {
        // Umgekehrte Reihenfolge der Registrierung.
        PluginInterface.UiBuilder.OpenConfigUi -= settings.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= chatWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= DrawWindows;
        Framework.Update -= OnFrameworkUpdate;
        ClientState.Logout -= OnLogout;
        CommandManager.RemoveHandler(SnoopCommand);
        CommandManager.RemoveHandler(SettingsCommand);
        CommandManager.RemoveHandler(ChatCommand);

        // Solange noch alles da ist.
        KeepSession();

        groupWatcher.Dispose();
        tellRequests.Dispose();
        namePlaceholder.Dispose();
        personIds.Dispose();
        tooltipMover.Dispose();
        copyShortcut.Dispose();
        // Zuerst den Original-Chat zurückholen.
        nativeChat.Dispose();
        windowSystem.RemoveAllWindows();
        chatLog.Received -= spelling.Hear;
        chatLog.Received -= chatSender.OnReceived;
        chatSender.Dispose();
        fonts.Dispose();
        titleFont.Dispose();
        setup.Dispose();
        settings.Dispose();
        chatLog.Dispose();
    }

    private void OnChatCommand(string command, string arguments) => chatWindow.Toggle();

    // Gemessen, damit ein einzelner Ruckler im Protokoll zugeordnet werden kann.
    private void DrawWindows()
    {
        FrameTiming.Begin();

        // Erst übernehmen, was gewählt wurde: Es gilt noch dem bisherigen Charakter.
        characterSettings.ApplyTakeOver();
        if (loggedIn is { } character)
        {
            characterSettings.LogIn(character.ContentId, character.Name, character.World);
            RestoreSession(character.ContentId);
        }

        // Erst eingeloggt ist der Chat daneben zu sehen; mitten im Kampf stört sie nur.
        if (configuration.SetupPending && !setup.IsOpen && loggedIn is not null && !IsBusy())
            setup.Open();

        whisperWindows.Sync();
        windowSystem.Draw();

        // Nach den Fenstern, damit der Regler den Kreis noch im selben Bild zeigt.
        rangeCircle.Draw();
        FrameTiming.End(Log);
    }

    // Beim Charakterwechsel soll der nächste weder Verlauf noch Eingaben sehen.
    private void OnLogout(int type, int code)
    {
        chatSender.Reset();
        chatLog.Clear();
        personIds.Clear();
        spelling.Clear();
        // Zuerst die Fenster, sonst reichten sie ihre Entwürfe an den Chat weiter.
        whisperWindows.Reset();
        chatWindow.ResetSession();
        snooper.Clear();
        ownCharacter = null;
        loggedIn = null;
        earlier = null;
    }

    /// <summary>
    /// Bei einem Update geht das Plugin aus und gleich wieder an, mitten im Spiel. Der Chat wartet
    /// so lange in <see cref="SessionMemory"/>.
    /// </summary>
    private void KeepSession()
    {
        // Was auch schiefgeht: Das Plugin muss trotzdem sauber ausgehen.
        try
        {
            // Noch gar nicht zurückgeholt, dann wartet es weiter.
            if (earlier is null && loggedIn is { } character)
            {
                earlier = sessionKeeper.Keep(character.ContentId) with
                {
                    KeptAt = Environment.TickCount64,
                    GameLines = GameLog.Lines,
                };
            }

            if (earlier is not null)
                SessionMemory.Keep(earlier);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Der Chat konnte nicht über das Update gerettet werden.");
        }
    }

    private void RestoreSession(ulong contentId)
    {
        if (earlier is not { } session)
            return;

        earlier = null;

        // Ein anderer Charakter, oder derselbe nach einem Logout, den das Plugin nicht mitbekam.
        if (session.Character != contentId || session.IsFromEarlierLogin(Environment.TickCount64, GameLog.Lines))
            return;

        try
        {
            sessionKeeper.Restore(session);
            foreach (var entry in session.Entries)
                spelling.Hear(entry);
            Log.Debug($"{session.Entries.Count} Nachrichten von vor dem Update sind wieder da.");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Der Chat von vor dem Update konnte nicht ganz zurückgeholt werden.");
        }
    }

    private void OnSettingsSwitched()
    {
        // Wer lange nicht angemeldet war, kann noch Angaben aus einer früheren Version haben.
        configuration.EnsureTabs();
        ShareAppearance();
        snooperWindow.IsOpen = configuration.SnooperOpen;
        SaveConfiguration();
    }

    /// <summary>
    /// Farben und ausgeblendete RP-Zeichen gelten überall, wo Nachrichten stehen, auch in der
    /// Vorschau der Einstellungen, wenn der Chat selbst gerade nicht zu sehen ist.
    /// </summary>
    private void ShareAppearance()
    {
        ChatColors.Chosen = configuration.Colors;
        ChatMessageRenderer.HiddenMarkers = configuration.HiddenMarkers;
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        nameMask.OwnName = OwnCharacter()?.Name;

        // Inzwischen ausgeloggt: Der Chat von vorher ist vorbei.
        if (!ClientState.IsLoggedIn)
            earlier = null;

        if (ClientState.IsLoggedIn && PlayerState.IsLoaded
            && PlayerState.ContentId is not 0 and var contentId && contentId != loggedIn?.ContentId)
        {
            loggedIn = new LoggedInCharacter(
                contentId, PlayerState.CharacterName, PlayerState.HomeWorld.ValueNullable?.Name.ExtractText() ?? string.Empty);
        }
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
        characterSettings.Store();
        PluginInterface.SavePluginConfig(configuration);
        ApplyLanguage();

        chatCommandInfo.HelpMessage = L.CommandChat;
        settingsCommandInfo.HelpMessage = L.HelpSettings;
        snoopCommandInfo.HelpMessage = L.CommandSnoop;

        // Nach einem Sprachwechsel stehen die Namen der Gegenstände in anderen Dateien.
        items.Preload();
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
        // Dalamud meldet das Ausloggen, bevor das Spiel es verarbeitet: Kurz danach steht der alte
        // Charakter noch in der Objekttabelle und käme sonst zum nächsten mit.
        if (!ClientState.IsLoggedIn)
            ownCharacter = null;
        else if (ObjectTable.LocalPlayer is { } me)
            ownCharacter = (me.Name.TextValue, me.HomeWorld.ValueNullable?.Name.ExtractText() ?? string.Empty);

        return ownCharacter;
    }

    /// <summary>Der anvisierte Spieler, null bei NPCs, Objekten oder ohne Ziel.</summary>
    private static (string Name, string? World)? TargetedPlayer() =>
        TargetManager.Target is IPlayerCharacter player
            ? (player.Name.TextValue, player.HomeWorld.ValueNullable?.Name.ExtractText())
            : null;

    /// <summary>Im Kampf oder in einem Inhalt soll nichts von selbst aufgehen.</summary>
    private static bool IsBusy() =>
        Condition[ConditionFlag.InCombat]
        || Condition[ConditionFlag.BoundByDuty]
        || Condition[ConditionFlag.BoundByDuty56]
        || Condition[ConditionFlag.BoundByDuty95];

    private static bool IsInCutscene() =>
        Condition[ConditionFlag.OccupiedInCutSceneEvent]
        || Condition[ConditionFlag.WatchingCutscene]
        || Condition[ConditionFlag.WatchingCutscene78];
}
