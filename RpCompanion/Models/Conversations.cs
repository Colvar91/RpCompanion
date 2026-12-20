using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>Ein Flüstergespräch mit einer Person, dargestellt als eigener, nicht gespeicherter Tab.</summary>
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

    public string Name { get; }

    public string? World { get; private set; }

    public ChatTab Tab { get; }

    /// <summary>Alles danach gilt beim Aufgehen des Tabs als ungelesen.</summary>
    public long SeenId { get; }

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

    public void LearnWorld(string? world)
    {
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
    private readonly List<Conversation> open = [];
    private long processedId;
    private (IReadOnlyList<ChatEntry>? Entries, int Count) processed;

    public IReadOnlyList<Conversation> Open => open;

    /// <summary>Öffnet für jedes neue Flüstern den passenden Tab, auch wieder nach dem Schließen.</summary>
    public void Update(IReadOnlyList<ChatEntry> entries)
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
                open.Add(new Conversation(entry.SenderName, entry.SenderWorld, entry.LastId - 1));
            else
                conversation.LearnWorld(entry.SenderWorld);
        }

        processedId = newest;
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

    public void Clear() => open.Clear();

    /// <summary>Der Vorname genügt, solange er unter den offenen Gesprächen eindeutig ist.</summary>
    public string LabelFor(Conversation conversation)
    {
        var first = FirstName(conversation.Name);
        return open.Count(other => FirstName(other.Name) == first) > 1 ? conversation.Name : first;

        static string FirstName(string name) => name.Split(' ')[0];
    }
}
