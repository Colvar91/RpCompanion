using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>Ein abgebrochener Versand samt dem noch nicht gesendeten Text.</summary>
/// <param name="Owner">Die Eingabe, aus der er kam; nur sie bekommt ihn zurück.</param>
public sealed record SendAbort(string Reason, string Unsent, object? Owner);

/// <summary>Warum ein Befehl aus einem Menü oder Knopf nicht rauskonnte.</summary>
/// <param name="Owner">Die Eingabe in dem Fenster, in dem er gewählt wurde.</param>
public sealed record SendNotice(string Reason, object Owner);

/// <summary>
/// Übergibt Eingaben an das Spiel, genau so, als wären sie ins Chatfeld getippt
/// worden. Lange Nachrichten gehen in mehreren Teilen mit Pausen raus. Jeder Versand
/// geht auf eine Aktion des Nutzers zurück und kann abgebrochen werden.
/// </summary>
public sealed unsafe class ChatSender : IDisposable
{
    // Zeichenklassen, die das Chatfeld des Spiels zulässt.
    private const AllowedEntities ChatEntities = (AllowedEntities)0x27F;

    // So lange wird höchstens darauf gewartet, dass ein Teil im Chat erscheint. Bleibt das
    // Zusammensetzen beim Empfänger unter seinen 6 Sekunden.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(4);

    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IPluginLog log;

    private readonly Func<PhraseBook> phrases;
    private readonly Func<ContinuationMark> mark;
    private readonly Func<float> pauseSeconds;

    private readonly Queue<OutgoingPart> queue = new();
    private readonly PartPacing pacing = new(PartPacing.PauseOf(PartPacing.Default), Patience);
    private string queueText = string.Empty;
    private string queueCommand = string.Empty;
    private string queueChannel = string.Empty;
    private OutgoingPart? lastSent;

    // Der Name des Kanals und an wen man darin flüstert, wie sie zuletzt vom Spiel kamen.
    private byte[] rawLabel = [];
    private byte[] rawTellName = [];

    // Die Eingabe, deren langer Text gerade rausgeht.
    private object? owner;
    private bool echo;

    // Während auf den Teil gewartet wurde, kam eine Fehlermeldung. Ob sie ihm galt, zeigt
    // sich erst, wenn er bis zum Ende der Wartezeit nicht im Chat erscheint.
    private bool errorSeen;
    private SendAbort? pendingAbort;
    private SendNotice? pendingNotice;

    // Was zuletzt ankam, während auf einen Teil gewartet wurde; nur fürs Protokoll.
    private string lastSeenWhileWaiting = "nichts";
    private bool unrecognizedReported;

    /// <param name="phrases">Das Wörterbuch; leer, solange es noch geladen wird.</param>
    /// <param name="mark">Woran Leser ohne Plugin erkennen, dass noch ein Teil kommt.</param>
    /// <param name="pauseSeconds">Mindestpause zwischen zwei Teilen, siehe <see cref="PartPacing"/>.</param>
    public ChatSender(
        IFramework framework,
        IClientState clientState,
        IPluginLog log,
        Func<PhraseBook> phrases,
        Func<ContinuationMark> mark,
        Func<float> pauseSeconds)
    {
        this.framework = framework;
        this.clientState = clientState;
        this.log = log;
        this.phrases = phrases;
        this.mark = mark;
        this.pauseSeconds = pauseSeconds;

        framework.Update += OnFrameworkUpdate;
    }

    /// <summary>Name des Kanals, in den Text ohne Befehl gesendet wird.</summary>
    public string CurrentChannelLabel { get; private set; } = string.Empty;

    /// <summary>Wem das Spiel zuletzt geflüstert hat; der Name steht dann auch im Namen des Kanals.</summary>
    public string CurrentTellName { get; private set; } = string.Empty;

    /// <summary>Das gewählte Fortsetzungszeichen; ändert es sich, sehen die Teile anders aus.</summary>
    public ContinuationMark Mark => mark();

    /// <summary>So würde der Text gesendet, mit dem gewählten Fortsetzungszeichen.</summary>
    public SplitResult Split(string text) => MessageSplitter.Split(text, mark());

    /// <summary>Teile des laufenden Versands, 0 wenn nichts läuft.</summary>
    public int TotalParts { get; private set; }

    public int SentParts { get; private set; }

    public bool IsSending => TotalParts > 0;

    /// <summary>Liefert einmalig den Abbruch eines laufenden Versands, sonst null.</summary>
    public SendAbort? TakeAbort(object asking) =>
        pendingAbort?.Owner == asking ? Interlocked.Exchange(ref pendingAbort, null) : null;

    /// <summary>Ob gerade ein langer Text aus dieser Eingabe rausgeht.</summary>
    public bool IsSendingFor(object asking) => IsSending && owner == asking;

    /// <summary>Was aus der einen Eingabe rausgeht, soll bei Problemen in die andere zurück.</summary>
    /// <returns>Falsch, wenn von dort gerade nichts unterwegs ist.</returns>
    public bool Reassign(object from, object to)
    {
        if (pendingAbort is { } abort && abort.Owner == from)
        {
            pendingAbort = abort with { Owner = to };
            return true;
        }

        if (!IsSendingFor(from))
            return false;

        owner = to;
        return true;
    }

    /// <summary>Liefert einmalig, warum ein Befehl aus einem Menü dieses Fensters nicht rauskonnte, sonst null.</summary>
    public string? TakeNotice(object asking) =>
        pendingNotice?.Owner == asking ? Interlocked.Exchange(ref pendingNotice, null)?.Reason : null;

    /// <summary>
    /// Ein Befehl aus einem Menü oder Knopf, etwa "/check &lt;t&gt;". Kann er nicht raus (es
    /// läuft noch ein langer Versand), erscheint der Grund unter der Eingabe.
    /// </summary>
    /// <param name="input">Die Eingabe im selben Fenster wie das Menü.</param>
    public void SendCommand(string command, object input) => _ = framework.RunOnFrameworkThread(() =>
    {
        if (Send(command) is { } problem)
            pendingNotice = new SendNotice(problem, input);
    });

    /// <param name="sender">Die Eingabe, die einen Abbruch später zurückbekommt.</param>
    /// <returns>null bei Erfolg, sonst eine Fehlermeldung für den Nutzer.</returns>
    public Task<string?> SendAsync(string text, object sender)
    {
        // "/me" ist aus anderen Spielen gewohnt, FFXIV nennt den Befehl "/em".
        if (text.StartsWith("/me ", StringComparison.OrdinalIgnoreCase))
            text = "/em " + text[4..];

        return framework.RunOnFrameworkThread(() => Send(text, sender));
    }

    /// <summary>Das Plugin geht gleich aus: Was noch nicht raus ist, bekommt die Eingabe zurück.</summary>
    public void Interrupt() => Stop(L.SendingCancelled);

    public Task CancelAsync() => framework.RunOnFrameworkThread(() => Stop(L.SendingCancelled));

    /// <summary>
    /// Beim Ausloggen: Reste verwerfen, statt sie zurückzugeben. Sonst stünden sie beim
    /// nächsten Charakter wieder im Eingabefeld.
    /// </summary>
    public void Reset()
    {
        Finish();
        pendingAbort = null;
        pendingNotice = null;
    }

    public void Dispose()
    {
        framework.Update -= OnFrameworkUpdate;
        queue.Clear();
    }

    private string? Send(string text, object? sender = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return L.EmptyMessage;

        if (IsSending)
            return L.StillSending;

        var split = Split(text);
        if (split.Error is not null)
            return split.Error;

        // Erst alles prüfen, damit nicht mitten in der Reihe etwas abgelehnt wird.
        var refused = split.Parts.SelectMany(part => RefusedIn(part.Message)).Distinct().ToList();
        if (refused.Count > 0)
            return L.ForbiddenCharacters(RefusedCharacters.Describe(refused));

        if (split.Parts.Count == 1)
            return TrySend(split.Parts[0].Message) ? null : L.SendFailedSeeLog;

        // Alles vorbereiten, bevor der erste Teil rausgeht: Erscheint er sofort im Chat,
        // wird er schon als Bestätigung erkannt.
        foreach (var part in split.Parts.Skip(1))
            queue.Enqueue(part);

        owner = sender;
        TotalParts = split.Parts.Count;
        SentParts = 1;
        queueText = text;
        queueCommand = split.Command;
        queueChannel = CurrentChannelLabel;
        lastSent = split.Parts[0];
        echo = MessageSplitter.Canonical(split.Command.TrimEnd()) is "/e" or "/echo";
        errorSeen = false;
        lastSeenWhileWaiting = "nichts";
        pacing.Pause = PartPacing.PauseOf(pauseSeconds());
        pacing.Sent(DateTime.UtcNow);

        if (!TrySend(split.Parts[0].Message))
        {
            Finish();
            return L.SendFailedSeeLog;
        }

        return null;
    }

    /// <summary>Was das Spiel aus der Nachricht entfernen würde; dann lieber gar nicht senden.</summary>
    private IReadOnlyList<string> RefusedIn(string text)
    {
        // Übersetzte Begriffe gehen als Nummer raus, geprüft wird der Text darum.
        text = phrases().WithoutPhrases(text);
        var message = Utf8String.FromString(text);
        try
        {
            message->SanitizeString(ChatEntities, null);
            return RefusedCharacters.Between(text, message->ToString());
        }
        finally
        {
            message->Dtor(true);
        }
    }

    private bool TrySend(string text)
    {
        var message = PhraseBook.HasPhrase(text)
            ? Utf8String.FromSequence([.. phrases().Encode(text), 0])
            : Utf8String.FromString(text);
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

        var unsent = queue.TryPeek(out var next)
            ? MessageSplitter.Rest(queueText, queueCommand, next)
            : string.Empty;

        pendingAbort = new SendAbort(L.SentSoFar(reason, SentParts, TotalParts), unsent, owner);
        Finish();
    }

    private void Finish()
    {
        queue.Clear();
        TotalParts = 0;
        SentParts = 0;
        owner = null;
        lastSent = null;
        errorSeen = false;
        pacing.Reset();
    }

    /// <summary>
    /// Ob diese Echo-Zeile der eigene Teil ist, der gerade mit /echo rausging. Alles andere im
    /// Echo stammt von Makros und Plugins.
    /// </summary>
    public bool IsOwnEcho(ChatEntry entry) =>
        echo && IsSending && pacing.Waiting && entry.Type == XivChatType.Echo
        && lastSent is not null && PartEcho.Matches(entry.Text, lastSent.Shown);

    /// <summary>
    /// Jede Nachricht, die im Chat ankommt. Erscheint der eigene Teil, ist er durch; meldet
    /// das Spiel vorher einen Fehler, wurde er abgelehnt.
    /// </summary>
    public void OnReceived(ChatEntry entry)
    {
        if (!IsSending || !pacing.Waiting)
            return;

        // Am Text erkannt, auch wenn das Spiel den eigenen Namen ungewohnt schreibt.
        var isPart = lastSent is not null && PartEcho.Matches(entry.Text, lastSent.Shown);
        if (isPart && !entry.IsOwn && !unrecognizedReported)
        {
            unrecognizedReported = true;
            log.Information($"Eigener Teil kam an, aber nicht als eigene Nachricht erkannt (Kanal {entry.Type}).");
        }

        if (entry.IsOwn || isPart || (echo && entry.Type == XivChatType.Echo))
        {
            // Der Teil ist da; ein Fehler von eben betraf etwas anderes, etwa den Kampf.
            pacing.Confirmed();
            errorSeen = false;
            if (queue.Count == 0)
                Finish();

            return;
        }

        if (entry.Type == XivChatType.ErrorMessage && pacing.IsRejection(DateTime.UtcNow))
            errorSeen = true;

        lastSeenWhileWaiting = $"{entry.Type}, eigen: {(entry.IsOwn ? "ja" : "nein")}";
    }

    /// <summary>Der letzte Teil blieb unbestätigt: abgelehnt, wenn es einen Fehler gab, sonst fertig.</summary>
    private void Settle()
    {
        if (errorSeen)
            Reject();
        else
            Finish();
    }

    /// <summary>Gibt den abgelehnten Teil und alles danach zurück ins Eingabefeld.</summary>
    private void Reject()
    {
        var unsent = MessageSplitter.Rest(queueText, queueCommand, lastSent ?? queue.Peek());
        pendingAbort = new SendAbort(L.SentSoFar(L.PartRejected, SentParts - 1, TotalParts), unsent, owner);
        Finish();
    }

    private void OnFrameworkUpdate(IFramework _)
    {
        ReadChannel();
        if (IsSending)
            SendNextPart();
    }

    private void ReadChannel()
    {
        var agent = AgentChatLog.Instance();
        var label = agent == null ? default : agent->ChannelLabel.AsSpan();
        var tellName = agent == null ? default : agent->TellPlayerName.AsSpan();
        if (label.SequenceEqual(rawLabel) && tellName.SequenceEqual(rawTellName))
            return;

        rawLabel = label.ToArray();
        rawTellName = tellName.ToArray();
        CurrentChannelLabel = SendChannels.CleanLabel(SeString.Parse(rawLabel).TextValue);
        CurrentTellName = SeString.Parse(rawTellName).TextValue;
    }

    private void SendNextPart()
    {
        if (!clientState.IsLoggedIn)
        {
            Stop(L.LoggedOut);
            return;
        }

        var now = DateTime.UtcNow;

        // Alles ist raus; es fehlt nur noch die Bestätigung des letzten Teils.
        if (queue.Count == 0)
        {
            if (!pacing.Waiting)
                Finish();
            else if (pacing.GaveUp(now))
                Settle();

            return;
        }

        // Ohne Befehl gilt der Kanal des Spiels. Wechselt er, ginge der Rest woanders hin.
        if (queueCommand.Length == 0 && CurrentChannelLabel != queueChannel)
        {
            Stop(L.ChannelChanged);
            return;
        }

        if (!pacing.CanSendNext(now))
            return;

        if (pacing.GaveUp(now))
        {
            // Nicht erschienen und dazu ein Fehler: Der Teil wurde abgelehnt.
            if (errorSeen)
            {
                Reject();
                return;
            }

            log.Information($"Teil nicht im Chat erschienen, es geht trotzdem weiter (zuletzt angekommen: {lastSeenWhileWaiting}).");
        }

        // Vor dem Senden auf Warten stellen: Erscheint der Teil sofort, zählt das schon.
        var previous = lastSent;
        lastSent = queue.Peek();
        errorSeen = false;
        lastSeenWhileWaiting = "nichts";
        pacing.Sent(now);

        if (!TrySend(lastSent.Message))
        {
            lastSent = previous;
            pacing.Reset();
            Stop(L.SendFailed);
            return;
        }

        queue.Dequeue();
        SentParts++;
    }
}
