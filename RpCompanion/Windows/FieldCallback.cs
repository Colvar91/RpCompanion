using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Der Rahmen um jeden Rückruf eines Textfelds. ImGui ruft ihn aus nativem Code auf, und eine
/// Ausnahme käme dort nicht mehr heraus: Sie würde das ganze Spiel beenden. Jedes Textfeld
/// braucht ihn, auch ohne eigenen Rückruf, sonst verzählt es sich bei Emojis und stürzt ab.
/// </summary>
public static class FieldCallback
{
    private static bool failed;

    /// <summary>Erfährt vom ersten Fehler; danach käme derselbe wohl in jedem Bild.</summary>
    public static Action<Exception>? Failed { get; set; }

    public static int Run(ImGuiInputTextCallbackDataPtr data, Action<ImGuiInputTextCallbackDataPtr>? handle = null)
    {
        try
        {
            Repair(data);
            handle?.Invoke(data);
        }
        catch (Exception ex)
        {
            if (!failed)
                Failed?.Invoke(ex);

            failed = true;
        }

        return 0;
    }

    /// <summary>
    /// Nimmt Emojis und Unsichtbares wieder heraus und berichtigt die Länge: Bei einem Emoji zählt
    /// Dalamud vier Bytes, im Feld stehen sechs, und der Cursor läge hinter dem Ende.
    /// </summary>
    private static unsafe void Repair(ImGuiInputTextCallbackDataPtr data)
    {
        data.BufTextLen = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(data.Buf).Length;

        if (StrayCharacters.LastIn(data.BufTextSpan) < 0)
            return;

        // Ausgewählt ist, was die Eingabehilfe gerade erst vorschlägt. Das tauscht sie selbst wieder
        // aus; bis dahin stimmt nur die Länge nicht, und das Feld gäbe den Text verkürzt zurück.
        if (data.SelectionStart != data.SelectionEnd)
        {
            var state = ImGuiP.GetInputTextState(ImGuiP.GetActiveID());
            if (!state.IsNull)
                state.CurLenA = data.BufTextLen;

            return;
        }

        while (StrayCharacters.LastIn(data.BufTextSpan) is >= 0 and var stray)
            data.DeleteChars(stray, StrayCharacters.Size);
    }
}
