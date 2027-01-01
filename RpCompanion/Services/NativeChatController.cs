using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace RpCompanion.Services;

/// <summary>
/// Schaltet den Chat des Spiels ab, solange unser Fenster ihn ersetzt: Er bleibt
/// ausgeblendet, und was in seinem Eingabefeld landen würde (Enter, "/", "Flüstern"
/// oder "Verlinken" aus einem Menü), geht in unseres.
/// <para>
/// Nur wenn unser Fenster gerade nicht zu sehen ist und jemand in den Spielchat
/// tippt, erscheint dieser kurz, damit niemand blind schreibt.
/// </para>
/// </summary>
public sealed unsafe class NativeChatController : IDisposable
{
    private static readonly string[] AddonNames =
        ["ChatLog", "ChatLogPanel_0", "ChatLogPanel_1", "ChatLogPanel_2", "ChatLogPanel_3"];

    // So lange darf der Text nach dem Aktivieren des Feldes auf sich warten lassen ("/").
    private const int EmptyFocusFrames = 3;

    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IKeyState keyState;
    private readonly IPluginLog log;
    private readonly IChatInputHost host;

    // Nur was wir selbst ausgeblendet haben, blenden wir auch wieder ein.
    private readonly HashSet<string> hiddenByUs = [];

    private bool enterWasDown;
    private int emptyFocusFrames;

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

        var input = ChatInput();
        var textInputActive = RaptureAtkModule.Instance()->IsTextInputActive();

        if (!host.IsShown)
        {
            if (textInputActive && input != null && HasFocus(input))
                Restore();
            else
                Hide();

            return;
        }

        Hide();

        if (input != null)
            TakeOver(input, textInputActive);

        // Strg+C kopiert gerade markierten Text und soll im Spiel nicht auch noch etwas auslösen.
        if (host.HasSelectedText && keyState[VirtualKey.CONTROL] && keyState[VirtualKey.C])
            keyState[VirtualKey.C] = false;

        // Alt+Enter (Vollbild) und Strg+Enter bleiben beim Spiel, ebenso Enter in
        // anderen Textfeldern wie der Marktsuche.
        if (enterPressed && !textInputActive && host.CanTakeEnter
            && !keyState[VirtualKey.MENU] && !keyState[VirtualKey.CONTROL])
        {
            keyState[VirtualKey.RETURN] = false;
            host.FocusInput();
        }
    }

    private static AtkComponentTextInput* ChatInput()
    {
        var addon = (AddonChatLog*)RaptureAtkUnitManager.Instance()->GetAddonByName("ChatLog", 1);
        return addon == null ? null : addon->TextInput;
    }

    private static bool HasFocus(AtkComponentTextInput* input)
    {
        if (input->IsActive)
            return true;

        var focused = AtkStage.Instance()->AtkInputManager->FocusedNode;
        return focused != null
            && (focused == (AtkResNode*)input->CollisionNode || focused == (AtkResNode*)input->OwnerNode);
    }

    private void TakeOver(AtkComponentTextInput* input, bool textInputActive)
    {
        var text = input->RawString.ToString();

        if (text.Length == 0)
        {
            // Das Feld ist aktiv, aber leer, etwa nach "Flüstern" aus einem Menü.
            if (!textInputActive || !HasFocus(input))
            {
                emptyFocusFrames = 0;
            }
            else if (++emptyFocusFrames >= EmptyFocusFrames)
            {
                emptyFocusFrames = 0;
                AtkStage.Instance()->ClearFocus();
                host.FocusInput();
            }

            return;
        }

        emptyFocusFrames = 0;
        host.InsertText(text);
        input->SetText(string.Empty);
        if (textInputActive)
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
