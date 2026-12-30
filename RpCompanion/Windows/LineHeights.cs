using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>Wovon die Höhe einer Nachricht abhängt. Ändert sich etwas, wird neu gemessen.</summary>
/// <param name="Font">Eine andere Schrift bricht anders um, auch wenn sie gleich groß ist.</param>
/// <param name="Names">Das Wort der Decknamen, null bei sichtbaren Namen; in jeder Sprache ist es anders lang.</param>
/// <param name="Markers">Welche RP-Zeichen fehlen, als Zahl; sie machen Zeilen kürzer.</param>
/// <param name="GameLook">Dort bricht jede Zeile selbst um und der Zeitstempel ist breiter.</param>
/// <param name="RpNames">Der Stand der Namen aus den Profilen, siehe <see cref="RpNames.Shape"/>.</param>
public readonly record struct LineShape(
    float Width,
    ImFontPtr Font,
    float FontSize,
    bool Timestamps,
    bool Worlds,
    string? Names = null,
    int Markers = 0,
    bool GameLook = false,
    int RpNames = 0);

/// <summary>
/// Merkt sich, wie hoch jede Nachricht ist. Was nicht zu sehen ist, muss dann weder
/// umbrochen noch gezeichnet werden; das kostet bei vollem Verlauf sonst die Bildrate.
/// </summary>
public sealed class LineHeights
{
    // Nach der Nachricht als Objekt: Wächst ein Block, ist es ein neues. Alte verfallen von selbst.
    private readonly ConditionalWeakTable<ChatEntry, Measured> measured = new();

    public bool TryGet(ChatEntry entry, LineShape shape, out float height)
    {
        var found = measured.TryGetValue(entry, out var value) && value.Shape == shape;
        height = found ? value!.Height : 0;
        return found;
    }

    /// <summary>
    /// Die zuletzt gemessene Höhe, auch wenn sie zu einer anderen Form gehört: als
    /// Schätzung, bis die Nachricht neu gemessen ist.
    /// </summary>
    public float? Previous(ChatEntry entry) => measured.TryGetValue(entry, out var value) ? value.Height : null;

    public void Set(ChatEntry entry, LineShape shape, float height) =>
        measured.AddOrUpdate(entry, new Measured(shape, height));

    private sealed record Measured(LineShape Shape, float Height);
}
