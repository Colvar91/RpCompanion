using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>Ein abgebrochener Versand samt dem noch nicht gesendeten Text.</summary>
public sealed record SendAbort(string Reason, string Unsent);

/// <summary>
/// Übergibt Eingaben an das Spiel, genau so, als wären sie ins Chatfeld getippt
/// worden. Lange Nachrichten gehen in mehreren Teilen mit Pausen raus. Jeder Versand
/// geht auf eine Aktion des Nutzers zurück und kann abgebrochen werden.
/// </summary>
public sealed unsafe class ChatSender : IDisposable
{
    // Zeichenklassen, die das Chatfeld des Spiels zulässt.
    private const AllowedEntities ChatEntities = (AllowedEntities)0x27F;

    // Pause zwischen zwei Teilen, damit der Spam-Schutz des Spiels nicht greift.
    private static readonly TimeSpan PartDelay = TimeSpan.FromSeconds(1.5);

    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IPluginLog log;

    private readonly Queue<OutgoingPart> queue = new();
    private string queueCommand = string.Empty;
    private string queueChannel = string.Empty;
    private DateTime nextPartAt;
    private SendAbort? pendingAbort;

    public ChatSender(IFramework framework, IClientState clientState, IPluginLog log)
    {
        this.framework = framework;
        this.clientState = clientState;
        this.log = log;

        framework.Update += OnFrameworkUpdate;
    }

    /// <summary>Name des Kanals, in den Text ohne Befehl gesendet wird.</summary>
    public string CurrentChannelLabel { get; private set; } = string.Empty;

    /// <summary>Teile des laufenden Versands, 0 wenn nichts läuft.</summary>
    public int TotalParts { get; private set; }

    public int SentParts { get; private set; }

    public bool IsSending => TotalParts > 0;

    /// <summary>Liefert einmalig den Abbruch eines laufenden Versands, sonst null.</summary>
    public SendAbort? TakeAbort() => Interlocked.Exchange(ref pendingAbort, null);

    /// <returns>null bei Erfolg, sonst eine Fehlermeldung für den Nutzer.</returns>
    public Task<string?> SendAsync(string text)
    {
        // "/me" ist aus anderen Spielen gewohnt, FFXIV nennt den Befehl "/em".
        if (text.StartsWith("/me ", StringComparison.OrdinalIgnoreCase))
            text = "/em " + text[4..];

        return framework.RunOnFrameworkThread(() => Send(text));
    }

    public Task CancelAsync() => framework.RunOnFrameworkThread(() => Stop(L.SendingCancelled));

    /// <summary>
    /// Beim Ausloggen: Reste verwerfen, statt sie zurückzugeben. Sonst stünden sie beim
    /// nächsten Charakter wieder im Eingabefeld.
    /// </summary>
    public void Reset()
    {
        Finish();
        pendingAbort = null;
    }

    public void Dispose()
    {
        framework.Update -= OnFrameworkUpdate;
        queue.Clear();
    }

    private string? Send(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return L.EmptyMessage;

        if (IsSending)
            return L.StillSending;

        var split = MessageSplitter.Split(text);
        if (split.Error is not null)
            return split.Error;

        // Erst alles prüfen, damit nicht mitten in der Reihe etwas abgelehnt wird.
        if (!split.Parts.All(part => IsAllowed(part.Message)))
            return L.ForbiddenCharacters;

        if (!TrySend(split.Parts[0].Message))
            return L.SendFailedSeeLog;

        if (split.Parts.Count > 1)
        {
            foreach (var part in split.Parts.Skip(1))
                queue.Enqueue(part);

            TotalParts = split.Parts.Count;
            SentParts = 1;
            queueCommand = split.Command;
            queueChannel = CurrentChannelLabel;
            nextPartAt = DateTime.UtcNow + PartDelay;
        }

        return null;
    }

    private static bool IsAllowed(string text)
    {
        var message = Utf8String.FromString(text);
        try
        {
            // Würde das Spiel Zeichen entfernen, lieber gar nicht senden.
            message->SanitizeString(ChatEntities, null);
            return message->ToString() == text;
        }
        finally
        {
            message->Dtor(true);
        }
    }

    private bool TrySend(string text)
    {
        var message = Utf8String.FromString(text);
        try
        {
            UIModule.Instance()->ProcessChatBoxEntry(message);
            return true;
        }
        catch (Exception ex)
        {
            log.Error(ex, "Senden fehlgeschlagen.");
            return false;
        }
        finally
        {
            message->Dtor(true);
        }
    }

    private void Stop(string reason)
    {
        if (!IsSending)
            return;

        var unsent = queue.Count > 0
            ? queueCommand + string.Join(' ', queue.Select(part => part.Source))
            : string.Empty;

        pendingAbort = new SendAbort(L.SentSoFar(reason, SentParts, TotalParts), unsent);
        Finish();
    }

    private void Finish()
    {
        queue.Clear();
        TotalParts = 0;
        SentParts = 0;
    }

    private void OnFrameworkUpdate(IFramework _)
    {
        var agent = AgentChatLog.Instance();
        CurrentChannelLabel = agent == null
            ? string.Empty
            : SendChannels.CleanLabel(SeString.Parse(agent->ChannelLabel.AsSpan()).TextValue);

        if (IsSending)
            SendNextPart();
    }

    private void SendNextPart()
    {
        if (!clientState.IsLoggedIn)
        {
            Stop(L.LoggedOut);
            return;
        }

        // Ohne Befehl gilt der Kanal des Spiels. Wechselt er, ginge der Rest woanders hin.
        if (queueCommand.Length == 0 && CurrentChannelLabel != queueChannel)
        {
            Stop(L.ChannelChanged);
            return;
        }

        if (DateTime.UtcNow < nextPartAt)
            return;

        if (!TrySend(queue.Peek().Message))
        {
            Stop(L.SendFailed);
            return;
        }

        queue.Dequeue();
        SentParts++;
        nextPartAt = DateTime.UtcNow + PartDelay;

        if (queue.Count == 0)
            Finish();
    }
}
