namespace RpCompanion.Models;

/// <summary>Der angemeldete Charakter; die Nummer bleibt auch nach Umbenennen oder Weltenwechsel gleich.</summary>
public sealed record LoggedInCharacter(ulong ContentId, string Name, string World)
{
    public bool Is(string name, string? world) => OwnName.IsSame(name, world, Name, World);
}
