namespace RpCompanion.Models;

/// <summary>
/// Erkennt, wann eine neue Gruppe beginnt: wenn man aus keiner Gruppe in eine kommt oder
/// keiner der bisherigen Mitspieler mehr dabei ist. Wer nur einzeln dazukommt oder geht,
/// ändert nichts.
/// </summary>
public sealed class GroupChange
{
    private HashSet<ulong>? previous;

    /// <param name="others">Die anderen Mitglieder, ohne einen selbst.</param>
    /// <returns>Ob damit eine neue Gruppe beginnt.</returns>
    public bool Update(IEnumerable<ulong> others)
    {
        var current = others.Where(id => id != 0).ToHashSet();
        var known = previous;
        previous = current;

        // Der erste Stand nach dem Einloggen ist keine neue Gruppe.
        if (known is null)
            return false;

        return current.Count > 0 && (known.Count == 0 || !known.Overlaps(current));
    }

    /// <summary>Beim Ausloggen: Der nächste Stand gilt wieder als Ausgangslage.</summary>
    public void Reset() => previous = null;
}
