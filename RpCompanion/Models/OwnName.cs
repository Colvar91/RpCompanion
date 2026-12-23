namespace RpCompanion.Models;

/// <summary>Erkennt den eigenen Namen, auch wenn das Spiel ihn abgekürzt anzeigt.</summary>
public static class OwnName
{
    /// <param name="shown">Absender, wie er ankommt, etwa "A. Wind" oder "Aria W.".</param>
    /// <param name="full">Voller Name des eigenen Charakters.</param>
    public static bool Matches(string shown, string full)
    {
        var a = shown.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var b = full.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return a.Length == b.Length && a.Zip(b).All(pair =>
            pair.First == pair.Second
            || (pair.First.Length == 2 && pair.First[1] == '.' && pair.First[0] == pair.Second[0]));
    }

    /// <summary>Derselbe Charakter: gleicher Name auf derselben Welt, soweit beide Welten bekannt sind.</summary>
    public static bool IsSame(string name, string? world, string ownName, string? ownWorld) =>
        name == ownName
        && (string.IsNullOrEmpty(world) || string.IsNullOrEmpty(ownWorld) || world == ownWorld);
}
