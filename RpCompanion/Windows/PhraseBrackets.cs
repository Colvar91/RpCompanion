using System.Numerics;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Färbt die Pfeile um übersetzte Begriffe wie im Spiel: links grün, rechts rot. Das geschieht
/// nach dem Zeichnen an den fertigen Buchstaben. So bleiben Umbruch und Abstände, wie sie sind,
/// und am Rand der Pfeile bleibt nichts von der Textfarbe stehen.
/// </summary>
public static class PhraseBrackets
{
    public static readonly Vector4 Green = new(0.36f, 0.86f, 0.32f, 1f);
    public static readonly Vector4 Red = new(0.96f, 0.29f, 0.27f, 1f);

    // Jeder Buchstabe ist ein Rechteck aus vier Ecken.
    private const int Corners = 4;

    /// <param name="start">Anzahl der Ecken in der Zeichenliste, bevor der Text dazukam.</param>
    /// <param name="text">Der gezeichnete Text.</param>
    public static void Tint(ImDrawListPtr draw, int start, string text)
    {
        if (text.Contains(PhraseBook.Open))
            Tint(draw, start, PhraseBook.Open, Green);

        if (text.Contains(PhraseBook.Close))
            Tint(draw, start, PhraseBook.Close, Red);
    }

    private static unsafe void Tint(ImDrawListPtr draw, int start, char bracket, Vector4 color)
    {
        // Ohne eigenes Zeichen in der Schrift steht dort ein Ersatz, der so bleibt.
        var glyph = ImGui.GetFont().FindGlyphNoFallback(bracket);
        if (glyph is null)
            return;

        // Woran man das Zeichen erkennt: an seinem Platz in der Schrifttextur.
        var topLeft = new Vector2(glyph->U0, glyph->V0);
        var bottomRight = new Vector2(glyph->U1, glyph->V1);
        var rgb = ImGui.ColorConvertFloat4ToU32(color) & 0x00FFFFFF;

        var vertices = draw.VtxBuffer;
        for (var i = start; i + Corners <= vertices.Size; i += Corners)
        {
            var quad = vertices.Data + i;
            if (quad[0].Uv != topLeft || quad[2].Uv != bottomRight)
                continue;

            // Halb ausgeblendeter Text behält seine Deckkraft.
            for (var corner = 0; corner < Corners; corner++)
                quad[corner].Col = (quad[corner].Col & 0xFF000000) | rgb;
        }
    }
}
