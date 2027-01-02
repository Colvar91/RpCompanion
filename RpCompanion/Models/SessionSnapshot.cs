using System.Text.Json;
using System.Text.Json.Serialization;

namespace RpCompanion.Models;

/// <summary>
/// Was ein Update des Plugins überdauern soll: der Chat eines Charakters, so wie er gerade ist.
/// Die nächste Version liest es womöglich mit anderen Klassen. Was sie nicht kennt, übergeht sie,
/// was ihr fehlt, behält seinen Anfangswert.
/// </summary>
public sealed record SessionSnapshot
{
    private static readonly JsonSerializerOptions Options = new()
    {
        IgnoreReadOnlyProperties = true,
        // Wer nicht in der Nähe war, ist unendlich weit weg.
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    /// <summary>Kennung des Charakters; ein anderer darf nichts davon sehen.</summary>
    public ulong Character { get; init; }

    /// <summary>Wann er abgelegt wurde, wie <see cref="Environment.TickCount64"/>; null aus einer älteren Version.</summary>
    public long? KeptAt { get; init; }

    /// <summary>Wie viele Zeilen der Spielchat bis dahin gezählt hatte.</summary>
    public int? GameLines { get; init; }

    /// <summary>Die zuletzt vergebene Nummer. Neue Nachrichten zählen danach weiter.</summary>
    public long LastId { get; init; }

    public IReadOnlyList<ChatEntry> Entries { get; init; } = [];

    public IReadOnlyList<long> ReadMentions { get; init; } = [];

    public IReadOnlyList<KeptConversation> Conversations { get; init; } = [];

    /// <summary>Je Tab, bis wohin schon gelesen ist.</summary>
    public IReadOnlyDictionary<Guid, long> SeenInTab { get; init; } = new Dictionary<Guid, long>();

    public Guid ActiveTab { get; init; }

    /// <summary>Das offene Gespräch als Platz in <see cref="Conversations"/>, null bei einem normalen Tab.</summary>
    public int? ActiveConversation { get; init; }

    /// <summary>Messenger: wer in welchem Fenster steht oder zuletzt stand.</summary>
    public IReadOnlyList<KeptPerson?> WhisperWindows { get; init; } = [];

    /// <summary>Angefangene Texte, siehe <see cref="Windows.ChatInputBar"/>.</summary>
    public IReadOnlyDictionary<string, string> Drafts { get; init; } = new Dictionary<string, string>();

    /// <summary>Gesendetes zum Zurückholen, siehe <see cref="InputHistory"/>.</summary>
    public IReadOnlyDictionary<string, List<string>> Sent { get; init; } = new Dictionary<string, List<string>>();

    public IReadOnlyDictionary<string, int> Pseudonyms { get; init; } = new Dictionary<string, int>();

    public KeptPerson? Snooped { get; init; }

    public bool SnooperPinned { get; init; }

    public IReadOnlyList<KnownPerson> Persons { get; init; } = [];

    /// <summary>So schnell ist niemand aus- und wieder eingeloggt; ein Update dauert kürzer.</summary>
    public const long ShortestRelogMilliseconds = 15_000;

    /// <summary>
    /// Ob sich der Charakter inzwischen neu eingeloggt hat, während das Plugin aus war und es nicht
    /// mitbekam: Dann hat der Spielchat neu zu zählen begonnen. Im Zweifel nein, denn bei einem Update
    /// soll nichts verloren gehen.
    /// </summary>
    /// <param name="now">Jetzt, wie <see cref="KeptAt"/>.</param>
    /// <param name="gameLines">Der Stand des Spielchats jetzt, wie <see cref="GameLines"/>.</param>
    public bool IsFromEarlierLogin(long now, int? gameLines) =>
        KeptAt is { } at && now - at >= ShortestRelogMilliseconds && gameLines < GameLines;

    public byte[] ToBytes() => JsonSerializer.SerializeToUtf8Bytes(this, Options);

    /// <remarks>Hat eine andere Version es unlesbar anders abgelegt, kommt irgendeine Ausnahme.</remarks>
    public static SessionSnapshot? FromBytes(byte[] data) => JsonSerializer.Deserialize<SessionSnapshot>(data, Options);
}

public sealed record KeptPerson(string Name, string? World);

public sealed record KeptConversation(
    string Name, string? World, uint WorldId, long SeenId, bool WindowOpen, bool Waiting);

public sealed record KnownPerson(string Name, string? World, uint WorldId, ulong ContentId, ulong AccountId);
