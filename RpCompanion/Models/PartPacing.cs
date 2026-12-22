namespace RpCompanion.Models;

/// <summary>
/// Der Takt beim Senden mehrerer Teile. Der nächste Teil geht erst raus, wenn der vorige
/// im Chat angekommen ist und eine Mindestpause vorbei ist. Bleibt die Bestätigung aus,
/// geht es nach einer Wartezeit trotzdem weiter. Meldet das Spiel in dieser Zeit einen
/// Fehler, wurde der Teil abgelehnt.
/// Die Pause ist nötig, obwohl jeder Teil bestätigt wird: Dass er im eigenen Chat steht,
/// heißt nicht, dass andere ihn bekommen. Zu schnell Gesendetes verschwindet ohne Meldung.
/// </summary>
public sealed class PartPacing(TimeSpan pause, TimeSpan patience)
{
    /// <summary>Kürzeste, längste und vorgegebene Pause in Sekunden.</summary>
    public const float Shortest = 1f;

    /// <summary>Länger nicht, sonst setzt <see cref="MessageMerger"/> kürzere Teile nicht mehr zusammen.</summary>
    public const float Longest = 3f;

    public const float Default = 2f;

    private DateTime sentAt;

    /// <summary>Mindestpause zwischen zwei Teilen.</summary>
    public TimeSpan Pause { get; set; } = pause;

    /// <summary>Eine Einstellung in Sekunden als erlaubte Pause.</summary>
    public static TimeSpan PauseOf(float seconds) =>
        TimeSpan.FromSeconds(float.IsFinite(seconds) ? Math.Clamp(seconds, Shortest, Longest) : Default);

    /// <summary>Ein Teil ist unterwegs und noch nicht im Chat angekommen.</summary>
    public bool Waiting { get; private set; }

    public void Sent(DateTime now)
    {
        sentAt = now;
        Waiting = true;
    }

    public void Confirmed() => Waiting = false;

    public void Reset() => Waiting = false;

    public bool CanSendNext(DateTime now) =>
        now - sentAt >= Pause && (!Waiting || now - sentAt >= patience);

    /// <summary>Ohne Bestätigung, aber auch ohne Fehler: Es geht weiter wie früher.</summary>
    public bool GaveUp(DateTime now) => Waiting && now - sentAt >= patience;

    /// <summary>Ein Fehler, während noch auf den Teil gewartet wird, betrifft ihn.</summary>
    public bool IsRejection(DateTime now) => Waiting && now - sentAt < patience;
}
