using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Eine empfangene Chatzeile als unveränderliche Kopie. SeString-Objekte werden
/// nicht aufbewahrt, nur der daraus gewonnene Text.
/// </summary>
/// <param name="Id">Fortlaufende Nummer, Grundlage für den Ungelesen-Zähler.</param>
/// <param name="Time">Lokale Empfangszeit.</param>
/// <param name="Type">Kanal laut Spiel.</param>
/// <param name="SenderName">Anzeigename; bei ausgehenden Tells der Empfänger.</param>
/// <param name="SenderWorld">Heimatwelt, falls das Spiel sie mitliefert.</param>
/// <param name="Text">Nachrichtentext ohne Formatierung, bei zusammengesetzten Blöcken der ganze.</param>
public sealed record ChatEntry(
    long Id,
    DateTime Time,
    XivChatType Type,
    string SenderName,
    string? SenderWorld,
    string Text)
{
    /// <summary>Nummer des zuletzt angefügten Teils.</summary>
    public long LastId { get; init; } = Id;

    /// <summary>Empfangszeit des zuletzt angefügten Teils.</summary>
    public DateTime LastTime { get; init; } = Time;

    /// <summary>Länge des zuletzt angefügten Teils.</summary>
    public int LastPartLength { get; init; } = Text.Length;

    /// <summary>Anklickbare Stellen, Positionen bezogen auf <see cref="Text"/>.</summary>
    public IReadOnlyList<ChatLink> Links { get; init; } = [];

    /// <summary>Heimatwelt des Absenders als Nummer; 0, wenn er kein anklickbarer Spieler ist.</summary>
    public uint SenderWorldId { get; init; }

    /// <summary>Vom eigenen Charakter geschrieben.</summary>
    public bool IsOwn { get; init; }

    /// <summary>Jemand anderes hat den eigenen Namen genannt.</summary>
    public bool IsMention { get; init; }

    /// <summary>Nummer des letzten Teils, der ihn nennt; zählt nur mit <see cref="IsMention"/>.</summary>
    public long MentionId { get; init; } = Id;

    /// <summary>Keine Nachricht, sondern eine Trennlinie, etwa "Neue Gruppe".</summary>
    public bool IsDivider { get; init; }

    /// <summary>Der letzte nummerierte Teil ist da, etwa "(3/3)": An diesen Block kommt nichts mehr.</summary>
    public bool IsComplete { get; init; }

    /// <summary>
    /// Entfernung des Absenders beim Empfang in Yalm, nur in Sagen, Rufen, Schreien und Emotes.
    /// Unendlich, wenn er nicht in der Nähe war; null, wo sich nichts messen ließ.
    /// </summary>
    public float? Distance { get; init; }

    /// <summary>
    /// Wie viel Zeit zwischen dem letzten Teil von <paramref name="earlier"/> und dieser Nachricht
    /// liegt. Das Umstellen auf Winter- oder Sommerzeit zählt nicht mit. Wird die Uhr sonst
    /// zurückgestellt, gilt der Sprung als vergangene Zeit, denn wie lange es wirklich war, weiß niemand.
    /// </summary>
    public TimeSpan Since(ChatEntry earlier) =>
        (Time.ToUniversalTime() - earlier.LastTime.ToUniversalTime()).Duration();
}
