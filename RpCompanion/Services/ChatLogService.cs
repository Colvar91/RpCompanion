using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Hört auf den Spielchat und hält die letzten Nachrichten im Speicher.
/// Verändert oder unterdrückt den originalen Chat nicht.
/// </summary>
public sealed class ChatLogService : IDisposable
{
    private readonly IChatGui chatGui;
    private readonly IPluginLog log;
    private readonly Configuration configuration;

    // Empfang und Zeichnen sind nicht garantiert derselbe Thread.
    private readonly Lock sync = new();
    private readonly List<ChatEntry> entries = [];
    private IReadOnlyList<ChatEntry> snapshot = [];
    private bool snapshotOutdated;
    private long lastId;
    private long lastSoundTick;

    private readonly Func<(string Name, string World)?> character;
    private readonly ChatArchive archive;
    private readonly Func<ChatEntry, float?> distanceOf;

    /// <param name="character">Der eigene Charakter, null wenn keiner angemeldet ist.</param>
    /// <param name="distanceOf">Wie weit der Absender weg steht, siehe <see cref="ChatEntry.Distance"/>.</param>
    /// <param name="lastId">Nach einem Update zählen die Nummern weiter, siehe <see cref="Restore"/>.</param>
    public ChatLogService(
        IChatGui chatGui,
        IPluginLog log,
        Configuration configuration,
        Func<(string Name, string World)?> character,
        ChatArchive archive,
        Func<ChatEntry, float?> distanceOf,
        long lastId = 0)
    {
        this.chatGui = chatGui;
        this.log = log;
        this.configuration = configuration;
        this.character = character;
        this.archive = archive;
        this.distanceOf = distanceOf;
        this.lastId = lastId;

        // Erst nachdem alle Plugins dran waren: Was ein Filter aus dem Spielchat
        // entfernt hat, soll auch hier nicht erscheinen.
        chatGui.ChatMessageUnhandled += OnChatMessage;
    }

    /// <summary>
    /// Stand aller Nachrichten, älteste zuerst. Wird nur nach Änderungen neu
    /// kopiert, kann also in jedem Frame ohne Allokation abgefragt werden.
    /// </summary>
    public IReadOnlyList<ChatEntry> GetEntries()
    {
        lock (sync)
        {
            if (snapshotOutdated)
            {
                snapshot = entries.ToArray();
                snapshotOutdated = false;
            }

            return snapshot;
        }
    }

    /// <summary>Die zuletzt vergebene Nummer.</summary>
    public long LastId
    {
        get
        {
            lock (sync)
                return lastId;
        }
    }

    /// <summary>Reiht die Nachrichten von vor einem Update wieder ein, vor allem, was inzwischen ankam.</summary>
    public void Restore(IReadOnlyList<ChatEntry> earlier)
    {
        lock (sync)
        {
            entries.InsertRange(0, earlier);
            HistoryLimit.Apply(entries, configuration.MaxChatMessages);
            snapshotOutdated = true;
        }
    }

    public void Clear()
    {
        lock (sync)
        {
            entries.Clear();
            snapshotOutdated = true;
        }
    }

    /// <summary>Eine Trennlinie im Gruppenverlauf, etwa "Neue Gruppe".</summary>
    public void AddDivider(string text)
    {
        ChatEntry divider;
        lock (sync)
        {
            divider = Dividers.Create(++lastId, DateTime.Now, text);
            if (!Dividers.Add(entries, divider))
                return;

            HistoryLimit.Apply(entries, configuration.MaxChatMessages);
            snapshotOutdated = true;
        }

        if (configuration.SaveHistory && character() is { } me)
            archive.Write(divider, $"{me.Name} {me.World}");
    }

    /// <summary>Ob diese Echo-Zeile ein Teil des eigenen Texts ist, der gerade mit /echo rausgeht.</summary>
    public Func<ChatEntry, bool> IsOwnEcho { get; set; } = _ => false;

    /// <summary>Jede angekommene Nachricht, bevor sie im Verlauf landet; im Framework-Thread.</summary>
    public event Action<ChatEntry>? Received;

    public void Dispose() => chatGui.ChatMessageUnhandled -= OnChatMessage;

    private void OnChatMessage(IChatMessage message)
    {
        // Eine Ausnahme hier darf den Chat des Spiels nicht stören.
        try
        {
            var player = message.Sender.Payloads.OfType<PlayerPayload>().FirstOrDefault();

            var raw = message.Message.TextValue;
            // Beim Emote setzt die Anzeige selbst das Leerzeichen nach dem Namen.
            var text = message.LogKind == XivChatType.CustomEmote ? raw.TrimStart() : raw;

            // Steuerbefehl für ACT, für Menschen ohne Bedeutung.
            if (ActCommands.IsEncounterEnd(message.LogKind, text))
                return;

            if (configuration.HideGilAdverts && AdvertFilter.IsAdvert(message.LogKind, text))
            {
                log.Debug($"Werbung ausgeblendet ({message.LogKind}).");
                return;
            }

            var entry = new ChatEntry(
                0, // Wird beim Einreihen vergeben.
                DateTime.Now,
                message.LogKind,
                // PlayerName ist frei von Symbolen wie Gruppennummer oder Freundesmarke.
                (player?.PlayerName ?? SendChannels.CleanLabel(message.Sender.TextValue)).Trim(),
                player?.World.ValueNullable?.Name.ExtractText(),
                text)
            {
                Links = ChatLinks.WithUrls(
                    ChatLinks.Shift(ChatLinks.Read(message.Message.Payloads), text.Length - raw.Length),
                    text),
                SenderWorldId = player?.World.RowId ?? 0,
            };

            if (character() is { } me)
            {
                entry = Recognize(entry, me.Name, me.World, hasPlayerLink: player is not null);

                // Beim Empfang, denn später kann die Person längst woanders stehen.
                entry = entry with { Distance = distanceOf(entry) };

                // Jeder Teil einzeln, so wie er ankommt.
                if (configuration.SaveHistory)
                    archive.Write(entry, $"{me.Name} {me.World}");
            }

            Received?.Invoke(entry);
            Notify(entry);
            Add(entry);
        }
        catch (Exception ex)
        {
            log.Error(ex, "Chatnachricht konnte nicht verarbeitet werden.");
        }
    }

    /// <summary>Merkt sich, ob die Nachricht von einem selbst ist oder einen anspricht.</summary>
    private ChatEntry Recognize(ChatEntry entry, string ownName, string ownWorld, bool hasPlayerLink)
    {
        // Der eigene Name kommt ohne Link und je nach Spieleinstellung abgekürzt. Mit Link kann
        // es auch jemand sein, der auf einer anderen Welt genauso heißt.
        var isOwn = entry.Type == XivChatType.TellOutgoing || IsOwnEcho(entry)
            || (hasPlayerLink
                ? OwnName.IsSame(entry.SenderName, entry.SenderWorld, ownName, ownWorld)
                : OwnName.Matches(entry.SenderName, ownName));
        var isMention = !isOwn && ChatLinks.SenderOf(entry) is not null
            && MentionFinder.Mentions(entry.Text, MentionFinder.NamesFor(ownName, configuration.MentionWords));

        return entry with { IsOwn = isOwn, IsMention = isMention };
    }

    private void Notify(ChatEntry entry)
    {
        if (configuration.NotificationSound == 0
            || !(entry.IsMention || entry.Type == XivChatType.TellIncoming))
        {
            return;
        }

        // Mehrteilige Nachrichten sollen nur einmal klingen.
        var now = Environment.TickCount64;
        if (now - lastSoundTick < 4000)
            return;

        lastSoundTick = now;
        GameSound.Play(configuration.NotificationSound);
    }

    private void Add(ChatEntry entry)
    {
        lock (sync)
        {
            var id = ++lastId;
            entry = entry with { Id = id, LastId = id, MentionId = id };

            // Teile einer langen Nachricht wachsen zu einem Block zusammen.
            MessageMerger.Append(entries, entry);

            HistoryLimit.Apply(entries, configuration.MaxChatMessages);

            snapshotOutdated = true;
        }
    }
}
