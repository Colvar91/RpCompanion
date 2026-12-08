namespace RpCompanion.Models;

/// <summary>
/// Ist der Verlauf voll, fällt mit jeder neuen Nachricht eine alte weg. Wer
/// hochgescrollt hat, soll trotzdem dieselbe Stelle weiterlesen können.
/// </summary>
public static class ScrollAnchor
{
    /// <summary>Höhe dessen, was seit dem letzten Zeichnen oberhalb der Ansicht weggefallen ist.</summary>
    /// <param name="before">Die Nachrichten beim letzten Zeichnen.</param>
    /// <param name="now">Die Nachrichten jetzt.</param>
    /// <param name="heightOf">Platz samt Abstand, den eine Nachricht belegt hat; 0, wenn keinen.</param>
    /// <param name="scroll">Wie weit zuletzt gescrollt war.</param>
    public static float RemovedAbove(
        IReadOnlyList<ChatEntry> before,
        IReadOnlyList<ChatEntry> now,
        Func<ChatEntry, float> heightOf,
        float scroll)
    {
        // Nach Nummer: Ein gewachsener Block ist ein neues Objekt, aber nicht weg.
        var remaining = now.Select(entry => entry.Id).ToHashSet();
        var top = 0f;
        var removed = 0f;

        foreach (var entry in before)
        {
            // Ab hier ist es zu sehen oder liegt darunter und verschiebt nichts.
            if (top >= scroll)
                break;

            var height = heightOf(entry);
            if (!remaining.Contains(entry.Id))
                removed += Math.Min(height, scroll - top);

            top += height;
        }

        return removed;
    }
}
