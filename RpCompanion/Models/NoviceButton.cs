namespace RpCompanion.Models;

/// <summary>Was der Neulings-Knopf gerade tut, wie im Chat des Spiels.</summary>
public enum NoviceButton
{
    /// <summary>Kein Knopf: Der Neulings-Chat steht diesem Charakter nicht offen.</summary>
    None,

    /// <summary>Am Neulings-Chat teilnehmen.</summary>
    Join,

    /// <summary>Man ist dabei: die Teilnehmerliste zeigen, über die man ihn auch verlässt.</summary>
    Members,
}

public static class NoviceButtons
{
    /// <param name="isMember">Nimmt gerade am Neulings-Chat teil.</param>
    /// <param name="isEligible">Mentor, Neuling oder Rückkehrer.</param>
    public static NoviceButton For(bool isMember, bool isEligible) =>
        isMember ? NoviceButton.Members : isEligible ? NoviceButton.Join : NoviceButton.None;
}
