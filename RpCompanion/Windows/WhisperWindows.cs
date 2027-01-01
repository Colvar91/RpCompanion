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

    /// <summary>Die Eingabe des Fensters mit diesem Gespräch, null, wenn es nicht zu sehen ist.</summary>
    public ChatInputBar? InputOf(Conversation conversation) =>
        windows.Find(window => window.Conversation == conversation && window.IsShown)?.Input;

    /// <summary>Vor dem Zeichnen aufrufen: öffnet und schließt Fenster passend zu den Gesprächen.</summary>
    public void Sync()
    {
        foreach (var window in windows)
        {
            if (window.Conversation is not { } shown)
                continue;

            var closed = !chat.Conversations.Open.Contains(shown);
            if (closed || !shown.WindowOpen)
                window.Release(chat.Input);
            if (closed)
                chat.Input.Forget(shown.Tab);
        }

        foreach (var conversation in chat.Conversations.Open)
        {
            if (conversation.WindowOpen && !windows.Exists(window => window.Conversation == conversation))
                FreeFor(conversation).Show(conversation, chat.Input);
        }
    }

    /// <summary>Beim Ausloggen: Ein anderer Charakter soll nichts davon sehen.</summary>
    public void Reset() => windows.ForEach(window => window.Reset());

    /// <summary>
    /// Vor einem Update: Alle Entwürfe gehen an den Chat, der sie aufhebt. Liefert, wer in welchem
    /// Fenster stand.
    /// </summary>
    public IReadOnlyList<KeptPerson?> Keep()
    {
        windows.ForEach(window => window.Release(chat.Input));
        return [.. windows.Select(window => window.Place)];
    }

    /// <summary>Danach steht jedes Gespräch wieder in seinem Fenster und damit am selben Platz.</summary>
    public void Restore(IReadOnlyList<KeptPerson?> places)
    {
        for (var i = 0; i < places.Count; i++)
        {
            if (i == windows.Count)
                windows.Add(create(i));

            if (windows[i].Conversation is null)
                windows[i].Place = places[i];
        }
    }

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
