namespace RpCompanion.Models;

/// <summary>
/// Ein Spielcharakter, erkannt an Name und Heimatwelt. Bewusst ohne Account- oder
/// Content-IDs: Solche Kennungen anderer Spieler werden nicht gesammelt.
/// </summary>
public sealed record CharacterId(string Name, string World)
{
    public string Key => $"{Name}@{World}";

    /// <summary>
    /// Passt eine Absenderangabe aus dem Chat zu diesem Charakter? Vor dem Namen darf
    /// ein Symbol stehen (Gruppennummer), aber kein Teil eines längeren Namens.
    /// </summary>
    public bool Matches(string senderName, string? senderWorld)
    {
        if (!senderName.EndsWith(Name, StringComparison.Ordinal) || (senderWorld is not null && senderWorld != World))
            return false;

        var start = senderName.Length - Name.Length;
        if (start == 0)
            return true;

        var before = senderName[start - 1];
        return !char.IsLetter(before) && before is not ('\'' or '-' or ' ');
    }
}
