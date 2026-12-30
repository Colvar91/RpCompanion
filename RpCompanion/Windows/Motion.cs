using Dalamud.Bindings.ImGui;

namespace RpCompanion.Windows;

/// <summary>
/// Weiche Übergänge: Jeder Wert nähert sich seinem Ziel, schnell zu Beginn und sanft am Ende.
/// Wer in Dalamud Bewegungen reduziert hat, sieht gleich das Ergebnis.
/// </summary>
/// <param name="reduced">Ob Bewegungen reduziert werden sollen.</param>
public sealed class Motion(Func<bool> reduced)
{
    // Nach einem Ruckler oder Ladebildschirm soll nichts springen.
    private const float LongestFrame = 0.05f;

    private readonly Dictionary<uint, float> values = [];

    public bool Reduced => reduced();

    /// <summary>Der Wert auf dem Weg zum Ziel. Beim ersten Mal steht er schon dort.</summary>
    /// <param name="speed">Je größer, desto schneller; 14 braucht etwa eine Viertelsekunde.</param>
    public float To(uint id, float target, float speed = 14f)
    {
        var value = values.TryGetValue(id, out var current) && !Reduced
            ? Step(current, target, ImGui.GetIO().DeltaTime, speed)
            : target;

        return values[id] = value;
    }

    /// <summary>Wo der Wert gerade steht, ohne ihn zu bewegen.</summary>
    public float Peek(uint id) => values.GetValueOrDefault(id);

    public float To(uint id, bool on, float speed = 14f) => To(id, on ? 1f : 0f, speed);

    /// <summary>Ein Schritt auf das Ziel zu; bei jeder Bildrate gleich schnell.</summary>
    public static float Step(float value, float target, float seconds, float speed)
    {
        var rest = (target - value) * MathF.Exp(-speed * Math.Clamp(seconds, 0f, LongestFrame));

        // Das letzte Stück ist nicht mehr zu sehen und nähme sonst kein Ende.
        return MathF.Abs(rest) < MathF.Max(0.001f, MathF.Abs(target) * 0.0005f) ? target : target - rest;
    }

    /// <summary>
    /// Wie weit eine Bewegung ist, 0 bis 1, sanft auslaufend.
    /// </summary>
    /// <param name="age">Sekunden seit dem Beginn, vorher negativ.</param>
    public float Entrance(float age, float duration) => Reduced ? 1f : EaseOut(age / duration);

    public static float EaseOut(float progress)
    {
        var rest = 1f - Math.Clamp(progress, 0f, 1f);
        return 1f - rest * rest * rest;
    }
}
