using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Blendet den Chat des Spiels aus, solange unser Fenster ihn ersetzt, und leitet
/// Enter in unser Eingabefeld um.
/// <para>
/// Sobald das Spiel selbst ein Textfeld aktiviert (Taste "/", Rechtsklick auf
/// "Flüstern", Marktsuche ...), wird der Original-Chat vorübergehend wieder
/// gezeigt, damit niemand blind tippt.
/// </para>
/// </summary>
public sealed unsafe class NativeChatController : IDisposable
{
    private static readonly string[] AddonNames =
        ["ChatLog", "ChatLogPanel_0", "ChatLogPanel_1", "ChatLogPanel_2", "ChatLogPanel_3"];

    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IKeyState keyState;
    private readonly IPluginLog log;
    private readonly IChatInputHost host;

    // Nur was wir selbst ausgeblendet haben, blenden wir auch wieder ein.
    private readonly HashSet<string> hiddenByUs = [];

    private bool enterWasDown;

    public NativeChatController(
        IFramework framework,
        IClientState clientState,
        IKeyState keyState,
        IPluginLog log,
        IChatInputHost host)
    {
        this.framework = framework;
        this.clientState = clientState;
        this.keyState = keyState;
        this.log = log;
        this.host = host;

        framework.Update += OnFrameworkUpdate;
    }

    public void Dispose()
    {
        framework.Update -= OnFrameworkUpdate;

        // Läuft sofort, wenn wir schon im Framework-Thread sind.
        if (!framework.RunOnFrameworkThread(Restore).Wait(TimeSpan.FromSeconds(1)))
            log.Warning("Original-Chat konnte nicht rechtzeitig wieder eingeblendet werden.");
    }

    private void OnFrameworkUpdate(IFramework _)
    {
        var enterDown = keyState[VirtualKey.RETURN];
        var enterPressed = enterDown && !enterWasDown;
        enterWasDown = enterDown;

        if (!clientState.IsLoggedIn || !host.WantsToReplaceNativeChat)
        {
            Restore();
            return;
        }

        if (host.IsShown)
            TakeOverNativeInput();

        if (RaptureAtkModule.Instance()->IsTextInputActive())
        {
            Restore();
            return;
        }

        Hide();

        // Alt+Enter (Vollbild) und Strg+Enter bleiben beim Spiel.
        if (enterPressed && host.CanTakeEnter
            && !keyState[VirtualKey.MENU] && !keyState[VirtualKey.CONTROL])
        {
            keyState[VirtualKey.RETURN] = false;
            host.FocusInput();
        }
    }

    /// <summary>
    /// Beim Verlinken ("Verlinken" am Gegenstand, Kartenmarke ...) schreibt das Spiel
    /// in sein eigenes, hier ausgeblendetes Eingabefeld. Das holen wir in unseres.
    /// </summary>
    private void TakeOverNativeInput()
    {
        var addon = (AddonChatLog*)RaptureAtkUnitManager.Instance()->GetAddonByName("ChatLog", 1);
        if (addon == null || addon->TextInput == null)
            return;

        var text = addon->TextInput->RawString.ToString();
        if (text.Length == 0)
            return;

        // Tippt jemand bewusst im Spielfeld (Taste "/"), nur beim Verlinken eingreifen.
        var isTyping = RaptureAtkModule.Instance()->IsTextInputActive();
        if (isTyping && !GamePlaceholders.ContainsLink(text))
            return;

        host.InsertText(text);
        addon->TextInput->SetText(string.Empty);
        if (isTyping)
            AtkStage.Instance()->ClearFocus();
    }

    private void Hide()
    {
        var manager = RaptureAtkUnitManager.Instance();
        foreach (var name in AddonNames)
        {
            var addon = manager->GetAddonByName(name, 1);
            if (addon != null && addon->IsVisible)
            {
                addon->IsVisible = false;
                hiddenByUs.Add(name);
            }
        }
    }

    private void Restore()
    {
        if (hiddenByUs.Count == 0)
            return;

        var manager = RaptureAtkUnitManager.Instance();
        foreach (var name in hiddenByUs)
        {
            var addon = manager->GetAddonByName(name, 1);
            if (addon != null)
                addon->IsVisible = true;
        }

        hiddenByUs.Clear();
    }
}
