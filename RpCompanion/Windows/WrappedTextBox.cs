using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Ein mehrzeiliges Textfeld, das am Rand umbricht und Absätze erlaubt. Jedes Feld braucht
/// seine eigene Instanz.
/// </summary>
public sealed class WrappedTextBox
{
    private readonly WrappedText text = new();

    // Der Text, den das Feld zuletzt zurückgab; ein anderer kommt von außen.
    private string? known;

    // Wofür der Umbruch zuletzt ausgerechnet wurde.
    private (string Text, float Width, float FontSize) wrapped;

    /// <summary>Das Feld wurde in diesem Bild verlassen.</summary>
    public bool Left { get; private set; }

    /// <param name="maxBytes">So lang darf der Text werden; gezählt wird wie bei ImGui in Bytes.</param>
    /// <returns>Wahr, wenn sich <paramref name="value"/> geändert hat.</returns>
    public bool Draw(string id, ref string value, int maxBytes, Vector2 size)
    {
        if (value != known)
        {
            text.Set(value);
            known = value;
        }

        var style = ImGui.GetStyle();
        var width = size.X - 2 * style.FramePadding.X - style.ScrollbarSize - 4 * ImGuiHelpers.GlobalScale;
        Wrap(width);

        // Nur zum Hineinreichen: Beim Tippen gilt, was OnEdit gesehen hat. So geht mit Escape
        // nichts verloren, ImGui stellte sonst den Text von vor dem Anklicken wieder her.
        var shown = text.Shown;
        ImGui.InputTextMultiline(
            id, ref shown, maxBytes, size, ImGuiInputTextFlags.CallbackAlways,
            (ImGuiInputTextCallbackDataPtr data) => OnEdit(data, width));
        Left = ImGui.IsItemDeactivated();

        var plain = text.Plain;
        if (plain == known)
            return false;

        value = known = plain;
        return true;
    }

    private int OnEdit(ImGuiInputTextCallbackDataPtr data, float width)
    {
        var shown = Encoding.UTF8.GetString(data.BufTextSpan);
        text.Edit(shown);
        Wrap(width);
        if (text.Shown == shown)
            return 0;

        // Leerzeichen und Zeilenwechsel sind gleich lang, der Cursor steht also weiter richtig.
        Encoding.UTF8.GetBytes(text.Shown, data.BufTextSpan);
        data.BufDirty = true;
        return 0;
    }

    private void Wrap(float width)
    {
        var fontSize = ImGui.GetFontSize();
        if (wrapped == (text.Shown, width, fontSize))
            return;

        text.Wrap(width, word => ImGui.CalcTextSize(word).X);
        wrapped = (text.Shown, width, fontSize);
    }
}
