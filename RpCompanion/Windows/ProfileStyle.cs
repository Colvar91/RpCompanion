using System.Numerics;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Die Farben der Profile, überall gleich: im Fenster, am Mauszeiger und im Chat.</summary>
public static class ProfileStyle
{
    // Dunkler darf ein Name nicht sein, sonst geht er vor dunklem Hintergrund unter.
    private const float DarkestName = 0.42f;

    /// <summary>Zur Auswahl für Namen; eigene sind auch möglich.</summary>
    public static readonly IReadOnlyList<int> NameColors =
        [0xE8C478, 0xF0914D, 0xE86A5C, 0xF08CB4, 0xC79BF2, 0x8FA8FF, 0x6FC8F0, 0x6FD9C0, 0x8CD97A, 0xD9D96F, 0xE6E4EC];

    /// <summary>Die Farbe eines Namens; zu dunkle werden aufgehellt.</summary>
    public static Vector4 NameColor(int? color)
    {
        if (color is null)
            return Theme.Gold;

        var chosen = FromRgb(color.Value);
        var brightness = 0.30f * chosen.X + 0.59f * chosen.Y + 0.11f * chosen.Z;
        return brightness >= DarkestName
            ? chosen
            : Vector4.Lerp(chosen, Vector4.One, (DarkestName - brightness) / (1f - brightness));
    }

    public static Vector4 FromRgb(int color) => new(
        (color >> 16 & 0xFF) / 255f, (color >> 8 & 0xFF) / 255f, (color & 0xFF) / 255f, 1f);

    public static int ToRgb(Vector3 color) =>
        Channel(color.X) << 16 | Channel(color.Y) << 8 | Channel(color.Z);

    public static Vector4 Of(RoleplayStatus status) => status switch
    {
        RoleplayStatus.InCharacter => new Vector4(0.49f, 0.85f, 0.52f, 1f),
        RoleplayStatus.OpenForContact => new Vector4(0.45f, 0.78f, 0.97f, 1f),
        RoleplayStatus.OutOfCharacter => new Vector4(0.91f, 0.48f, 0.42f, 1f),
        _ => Theme.Muted,
    };

    public static Vector4 Of(Relation relation) => relation switch
    {
        Relation.Friend => new Vector4(0.49f, 0.85f, 0.52f, 1f),
        Relation.Family => new Vector4(0.45f, 0.78f, 0.97f, 1f),
        Relation.Love => new Vector4(0.96f, 0.55f, 0.71f, 1f),
        Relation.Business => Theme.Gold,
        Relation.Neutral => new Vector4(0.80f, 0.79f, 0.84f, 1f),
        Relation.Enemy => new Vector4(0.91f, 0.42f, 0.38f, 1f),
        _ => Theme.Muted,
    };

    private static int Channel(float value) => (int)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f);
}
