using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Der Messenger: gibt jedem aufgeklappten Flüstergespräch ein Fenster. Die Fenster werden
/// wiederverwendet, deshalb merkt sich Dalamud ihre Plätze, ohne dass Namen gespeichert werden.
/// </summary>
/// <param name="create">Baut das Fenster mit dieser Nummer und meldet es an.</param>
public sealed class WhisperWindows(ChatWindow chat, Func<int, WhisperWindow> create)
{
    private readonly List<WhisperWindow> windows = [];

    /// <summary>Die Eingabe des Fensters, in dem man gerade ist, sonst null.</summary>
    public ChatInputBar? FocusedInput => windows.Find(window => window.HasFocus)?.Input;

    /// <summary>Vor dem Zeichnen aufrufen: öffnet und schließt Fenster passend zu den Gesprächen.</summary>
    public void Sync()
    {
        foreach (var window in windows)
        {
            if (window.Conversation is not { } shown)
                continue;

            if (!shown.WindowOpen || !chat.Conversations.Open.Contains(shown))
                window.Release(chat.Input);
        }

        foreach (var conversation in chat.Conversations.Open)
        {
            if (conversation.WindowOpen && !windows.Exists(window => window.Conversation == conversation))
                FreeFor(conversation).Show(conversation, chat.Input);
        }
    }

    /// <summary>Beim Ausloggen: Ein anderer Charakter soll nichts davon sehen.</summary>
    public void Reset() => windows.ForEach(window => window.Reset());

    /// <summary>Möglichst das Fenster, in dem die Person zuletzt stand, sonst das erste freie.</summary>
    private WhisperWindow FreeFor(Conversation conversation)
    {
        var free = windows.FindAll(window => window.Conversation is null);
        if (free.Find(window => window.WasWith(conversation)) is { } known)
            return known;

        if (free.Count > 0)
            return free[0];

        var created = create(windows.Count);
        windows.Add(created);
        return created;
    }
}
