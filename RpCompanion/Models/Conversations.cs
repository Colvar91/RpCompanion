using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Ein Flüstergespräch mit einer Person: ein eigener, nicht gespeicherter Tab im Chat oder,
/// mit dem Messenger, ein eigenes Fenster.
/// </summary>
public sealed class Conversation
{
    public Conversation(string name, string? world, long seenId)
    {
        Name = name;
        World = world;
        SeenId = seenId;
        Tab = new ChatTab
        {
            Name = name,
            Channels = [ChatChannelKind.Tell],
            SendCommand = CommandFor(name, world),
        };
    }

    /// <summary>Nach einem Update: dasselbe Gespräch wie vorher.</summary>
    public Conversation(KeptConversation kept)
        : this(kept.Name, kept.World, kept.SeenId)
    {
        WorldId = kept.WorldId;
        WindowOpen = kept.WindowOpen;
        Waiting = kept.Waiting;
    }

    public string Name { get; }

    public string? World { get; private set; }

    /// <summary>Nummer der Heimatwelt, 0 solange sie unbekannt ist.</summary>
    public uint WorldId { get; private set; }

    public ChatTab Tab { get; }

    /// <summary>Alles danach gilt beim Aufgehen als ungelesen.</summary>
    public long SeenId { get; set; }

    /// <summary>Messenger: Das Fenster ist aufgeklappt.</summary>
    public bool WindowOpen { get; private set; }

    /// <summary>Messenger: Das Fenster soll von selbst aufgehen, sobald es nicht mehr stört.</summary>
    public bool Waiting { get; internal set; }

    private bool wantsFocus;

    /// <param name="focus">Auf Wunsch geöffnet, dann kann man gleich schreiben.</param>
    public void OpenWindow(bool focus)
    {
        WindowOpen = true;
        Waiting = false;
        wantsFocus |= focus;
    }

    /// <summary>Klappt das Fenster zu; das Gespräch bleibt in der Liste.</summary>
    public void Minimize()
    {
        WindowOpen = false;
        Waiting = false;
        wantsFocus = false;
    }

    /// <summary>Liefert einmalig, ob die Eingabe den Fokus bekommen soll.</summary>
    public bool TakeFocus()
    {
        var wanted = wantsFocus;
        wantsFocus = false;
        return wanted;
    }

    /// <summary>
    /// Die kurzen Namen vor den Nachrichten im Messenger: Vornamen, außer beide heißen gleich.
    /// </summary>
    /// <param name="shorten">Falsch für Decknamen wie "Person B".</param>
    public static (string Me, string Other) Speakers(string me, string other, bool shorten)
    {
        if (!shorten)
            return (me, other);

        var myFirst = me.Split(' ')[0];
        var otherFirst = other.Split(' ')[0];
        return myFirst == otherFirst ? (me, other) : (myFirst, otherFirst);
    }

    /// <summary>Schrift, RP-Farben und Abstand wie im Tab, der sonst das Geflüsterte zeigt.</summary>
    public void StyleLike(IReadOnlyList<ChatTab> tabs)
    {
        var tells = tabs.FirstOrDefault(tab => tab.Preset == TabPreset.Tell) ?? tabs[0];
        Tab.FontSize = tells.FontSize;
        Tab.RpColors = tells.RpColors;
        Tab.MessageGap = tells.MessageGap;
    }

    public string FullName => World is { Length: > 0 } ? $"{Name} ({World})" : Name;

    public bool IsWith(string name, string? world) =>
        Name == name && (World is null || world is null || World == world);

    /// <summary>Gehört die Zeile in diesen Tab?</summary>
    public bool Shows(ChatEntry entry) => entry.Type switch
    {
        XivChatType.TellIncoming or XivChatType.TellOutgoing => IsWith(entry.SenderName, entry.SenderWorld),
        // Etwa "... konnte nicht gesendet werden", sonst bliebe das hier unbemerkt.
        XivChatType.ErrorMessage => entry.Text.Contains(Name, StringComparison.Ordinal),
        _ => false,
    };

    public void LearnWorld(string? world, uint worldId = 0)
    {
        if (worldId != 0)
            WorldId = worldId;

        if (World is not null || world is not { Length: > 0 })
            return;

        World = world;
        Tab.SendCommand = CommandFor(Name, world);
    }

    private static string CommandFor(string name, string? world) =>
        world is { Length: > 0 } ? $"/tell {name}@{world}" : $"/tell {name}";
}

/// <summary>Die offenen Flüstergespräche in der Reihenfolge, in der sie aufgegangen sind.</summary>
public sealed class ConversationList
{
    // Mehr Fenster gehen nicht von selbst auf; der Rest steht in der Liste.
    public const int MaxPopUps = 6;

    private readonly List<Conversation> open = [];
    private long processedId;
    private (IReadOnlyList<ChatEntry>? Entries, int Count) processed;

    public IReadOnlyList<Conversation> Open => open;

    /// <summary>Öffnet für jedes neue Flüstern das passende Gespräch, auch wieder nach dem Schließen.</summary>
    /// <param name="messenger">Neue Gespräche sollen ein Fenster bekommen, siehe <see cref="PopUp"/>.</param>
    public void Update(IReadOnlyList<ChatEntry> entries, bool messenger = false)
    {
        // Ohne neue Nachrichten ist es dieselbe Liste wie im Bild davor.
        if (ReferenceEquals(processed.Entries, entries) && processed.Count == entries.Count)
            return;

        processed = (entries, entries.Count);
        var newest = processedId;

        foreach (var entry in entries)
        {
            if (entry.LastId <= processedId)
                continue;

            newest = Math.Max(newest, entry.LastId);

            if (entry.Type is not (XivChatType.TellIncoming or XivChatType.TellOutgoing)
                || entry.SenderName.Length == 0)
            {
                continue;
            }

            var conversation = open.Find(candidate => candidate.IsWith(entry.SenderName, entry.SenderWorld));
            if (conversation is null)
            {
                conversation = new Conversation(entry.SenderName, entry.SenderWorld, entry.LastId - 1) { Waiting = messenger };
                open.Add(conversation);
            }

            conversation.LearnWorld(entry.SenderWorld, entry.SenderWorldId);
        }

        processedId = newest;
    }

    /// <summary>
    /// Messenger: Klappt die Fenster neuer Gespräche auf. Was man selbst zugeklappt hat, bleibt zu.
    /// </summary>
    /// <param name="busy">Etwa im Kampf: Dann warten sie, bis man Zeit hat.</param>
    public void PopUp(bool busy)
    {
        if (busy)
            return;

        foreach (var conversation in open.Where(conversation => conversation.Waiting))
        {
            if (open.Count(other => other.WindowOpen) < MaxPopUps)
                conversation.OpenWindow(focus: false);
            else
                conversation.Waiting = false;
        }
    }

    /// <summary>Öffnet das Gespräch auf Wunsch, ohne dass schon etwas geflüstert wurde.</summary>
    public Conversation OpenWith(string name, string? world, long seenId)
    {
        var conversation = open.Find(candidate => candidate.IsWith(name, world));
        if (conversation is null)
            open.Add(conversation = new Conversation(name, world, seenId));
        else
            conversation.LearnWorld(world);

        return conversation;
    }

    public void Close(Conversation conversation) => open.Remove(conversation);

    /// <summary>
    /// Nach einem Update: wieder die Gespräche von vorher. Was man da schon geschlossen hatte,
    /// geht durch altes Geflüstertes nicht noch einmal auf.
    /// </summary>
    /// <param name="lastId">Bis zu dieser Nachricht ist alles längst verteilt.</param>
    public void Restore(IReadOnlyList<Conversation> kept, long lastId)
    {
        open.RemoveAll(known => kept.Any(conversation => conversation.IsWith(known.Name, known.World)));
        open.InsertRange(0, kept);
        processedId = Math.Max(processedId, lastId);
    }

    public void Clear() => open.Clear();

    /// <summary>Der Vorname genügt, solange er unter den offenen Gesprächen eindeutig ist.</summary>
    public string LabelFor(Conversation conversation)
    {
        var first = FirstName(conversation.Name);
        return open.Count(other => FirstName(other.Name) == first) > 1 ? conversation.Name : first;

        static string FirstName(string name) => name.Split(' ')[0];
    }
}
