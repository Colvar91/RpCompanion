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
    private readonly ChatHistoryStore history;

    // Seit dem letzten Sichern geändert, und wann zuletzt gesichert wurde.
    private bool changed;
    private long lastSaveTick;
    private long saveSequence;

    // Zählt jedes Leeren mit; dazu, ob gerade ein Verlauf geladen wird. Solange darf nichts
    // gesichert werden, sonst überschriebe der halbe Stand den gespeicherten.
    private int generation;
    private bool restoring;

    /// <summary>So oft wird der Verlauf höchstens gesichert.</summary>
    private const int SaveInterval = 10_000;

    /// <param name="character">Der eigene Charakter, null wenn keiner angemeldet ist.</param>
    public ChatLogService(
        IChatGui chatGui,
        IPluginLog log,
        Configuration configuration,
        Func<(string Name, string World)?> character,
        ChatArchive archive,
        ChatHistoryStore history)
    {
        this.chatGui = chatGui;
        this.log = log;
        this.configuration = configuration;
        this.character = character;
        this.archive = archive;
        this.history = history;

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

    public void Clear()
    {
        lock (sync)
        {
            entries.Clear();
            snapshotOutdated = true;
            changed = true;

            // Ein Verlauf, der noch geladen wird, gehört nicht mehr hierher.
            generation++;
        }
    }

    /// <summary>
    /// Holt den Verlauf der letzten Sitzung dieses Charakters zurück, vor das, was seitdem
    /// schon angekommen ist. Wiederhergestelltes bekommt negative Nummern: Es zählt nicht
    /// als ungelesen und öffnet keine Flüster-Tabs.
    /// </summary>
    /// <remarks>Gelesen wird im Hintergrund, damit das Spiel beim Einloggen nicht ruckelt.</remarks>
    public void Restore(string owner)
    {
        int started;
        lock (sync)
        {
            started = generation;
            restoring = true;
        }

        _ = Task.Run(() =>
        {
            var saved = history.Load(owner);

            lock (sync)
            {
                restoring = false;

                // Inzwischen ausgeloggt oder geleert: nichts mehr einfügen.
                if (started != generation || saved.Count == 0)
                    return;

                entries.InsertRange(0, Restored(saved));
                HistoryLimit.Apply(entries, configuration.MaxChatMessages);
                snapshotOutdated = true;
            }
        });
    }

    /// <summary>Nummern von -n bis -1 in der alten Reihenfolge; Neues beginnt bei 1.</summary>
    public static IReadOnlyList<ChatEntry> Restored(IReadOnlyList<ChatEntry> saved) =>
    [
        .. saved.Select((entry, index) => entry with { Id = index - saved.Count, LastId = index - saved.Count }),
    ];

    /// <summary>Sichert sofort, etwa beim Ausloggen oder Entladen.</summary>
    public void SaveNow(string owner)
    {
        IReadOnlyList<ChatEntry> copy;
        long sequence;
        lock (sync)
        {
            if (restoring)
                return;

            copy = entries.ToArray();
            changed = false;
            sequence = ++saveSequence;
        }

        lastSaveTick = Environment.TickCount64;
        history.Save(owner, copy, sequence);
    }

    /// <summary>Sichert im Hintergrund, wenn sich etwas geändert hat und es Zeit ist.</summary>
    public void SaveIfDue(string owner)
    {
        if (!changed || Environment.TickCount64 - lastSaveTick < SaveInterval)
            return;

        IReadOnlyList<ChatEntry> copy;
        long sequence;
        lock (sync)
        {
            if (restoring)
                return;

            copy = entries.ToArray();
            changed = false;
            sequence = ++saveSequence;
        }

        lastSaveTick = Environment.TickCount64;
        _ = Task.Run(() => history.Save(owner, copy, sequence));
    }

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
                log.Debug($"Gil-Werbung ausgeblendet ({message.LogKind}).");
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
                entry = Recognize(entry, me.Name, hasPlayerLink: player is not null);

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
    private ChatEntry Recognize(ChatEntry entry, string ownName, bool hasPlayerLink)
    {
        // Der eigene Name kommt ohne Link und je nach Spieleinstellung abgekürzt.
        var isOwn = entry.Type == XivChatType.TellOutgoing || entry.SenderName == ownName
            || (!hasPlayerLink && OwnName.Matches(entry.SenderName, ownName));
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
            entry = entry with { Id = id, LastId = id };

            // Dieselbe Meldung noch einmal: nur der Zähler wächst.
            var repeated = Duplicates.FindRepeated(entries, entry);

            // Teile einer langen Nachricht wachsen zu einem Block zusammen.
            var continued = repeated < 0 ? MessageMerger.FindContinued(entries, entry) : -1;
            if (repeated >= 0)
                entries[repeated] = Duplicates.Repeat(entries[repeated], entry);
            else if (continued >= 0)
                entries[continued] = MessageMerger.Merge(entries[continued], entry);
            else
                entries.Add(entry);

            HistoryLimit.Apply(entries, configuration.MaxChatMessages);

            snapshotOutdated = true;
            changed = true;
        }
    }
}
