namespace RpCompanion.Models;

/// <summary>
/// Die Personen, mit denen man gerade spielt. Sie werden hervorgehoben; auf Wunsch
/// zeigen die öffentlichen Kanäle nur noch sie. Gilt nur für die laufende Sitzung.
/// </summary>
public sealed class Scene
{
    private readonly List<(string Name, string? World)> members = [];
    private bool onlyScene;

    /// <summary>Zählt bei jeder Änderung hoch; wer Ergebnisse aufhebt, bemerkt sie daran.</summary>
    public int Version { get; private set; }

    public int Count => members.Count;

    /// <summary>Andere in Sagen, Rufen, Schreien und Emotes ausblenden.</summary>
    public bool OnlyScene
    {
        get => onlyScene;
        set
        {
            onlyScene = value;
            Version++;
        }
    }

    public bool Contains(string name, string? world) => members.Any(member => Same(member, name, world));

    public void Add(string name, string? world)
    {
        if (Contains(name, world))
            return;

        members.Add((name, world));
        Version++;
    }

    public void Remove(string name, string? world)
    {
        members.RemoveAll(member => Same(member, name, world));
        Version++;
        if (members.Count == 0)
            OnlyScene = false;
    }

    public void Clear()
    {
        members.Clear();
        OnlyScene = false;
    }

    public bool IsMember(ChatEntry entry) =>
        !entry.IsOwn && members.Count > 0 && Contains(entry.SenderName, entry.SenderWorld);

    /// <summary>
    /// Privates, Gruppe und Gesellschaft bleiben immer sichtbar, ebenso Eigenes und alles,
    /// worin der eigene Name fällt.
    /// </summary>
    public bool Hides(ChatEntry entry) =>
        OnlyScene && members.Count > 0
        && ChatChannels.KindOf(entry.Type) is ChatChannelKind.Say or ChatChannelKind.Yell or ChatChannelKind.Shout
            or ChatChannelKind.CustomEmote or ChatChannelKind.StandardEmote
        && !entry.IsOwn && !entry.IsMention
        && !Contains(entry.SenderName, entry.SenderWorld);

    private static bool Same((string Name, string? World) member, string name, string? world) =>
        member.Name == name && (member.World is null || world is null || member.World == world);
}
