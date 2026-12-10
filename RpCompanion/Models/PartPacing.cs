namespace RpCompanion.Models;

/// <summary>
/// Der Takt beim Senden mehrerer Teile. Der nächste Teil geht erst raus, wenn der vorige
/// im Chat angekommen ist und eine Mindestpause vorbei ist. Bleibt die Bestätigung aus,
/// geht es nach einer Wartezeit trotzdem weiter. Meldet das Spiel in dieser Zeit einen
/// Fehler, wurde der Teil abgelehnt.
/// </summary>
public sealed class PartPacing(TimeSpan pause, TimeSpan patience)
{
    private DateTime sentAt;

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
        now - sentAt >= pause && (!Waiting || now - sentAt >= patience);

    /// <summary>Ohne Bestätigung, aber auch ohne Fehler: Es geht weiter wie früher.</summary>
    public bool GaveUp(DateTime now) => Waiting && now - sentAt >= patience;

    /// <summary>Ein Fehler, während noch auf den Teil gewartet wird, betrifft ihn.</summary>
    public bool IsRejection(DateTime now) => Waiting && now - sentAt < patience;
}
