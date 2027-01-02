using System.Runtime.InteropServices;
using System.Text;
using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Gibt einem Textfeld beim Einfügen den hergerichteten Text, siehe <see cref="PasteText"/>. Die
/// Zwischenablage selbst bleibt, wie sie ist: Ginge der Text über sie, wären Bilder und Formatierung
/// daraus weg, sobald man dasselbe noch woanders einfügt.
/// </summary>
public static unsafe class PasteSource
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte* ClipboardReader(void* userData);

    // Festgepinnt und mit einer Null am Ende, wie ImGui ihn liest.
    private static byte[] prepared = GC.AllocateArray<byte>(1, pinned: true);

    // ImGui kennt nur die Adresse; das Feld hält fest, was dahintersteht.
    private static readonly ClipboardReader Reader = static _ =>
        (byte*)Marshal.UnsafeAddrOfPinnedArrayElement(prepared, 0);

    /// <summary>Um das Textfeld legen, das womöglich gerade etwas einfügt: <c>using var paste = PasteSource.For(…)</c>.</summary>
    /// <param name="fieldActive">Ob im Feld geschrieben wird.</param>
    public static Scope For(bool fieldActive)
    {
        var io = ImGui.GetIO();
        var pasting = fieldActive
            && ((io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.V)) || (io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Insert)));
        if (!pasting)
            return default;

        var original = ImGui.GetClipboardText();
        if (string.IsNullOrEmpty(original) || PasteText.Flatten(original) is var usable && usable == original)
            return default;

        prepared = GC.AllocateArray<byte>(Encoding.UTF8.GetByteCount(usable) + 1, pinned: true);
        Encoding.UTF8.GetBytes(usable, prepared);

        var scope = new Scope(io.Handle->GetClipboardTextFn);
        io.Handle->GetClipboardTextFn = (void*)Marshal.GetFunctionPointerForDelegate(Reader);
        return scope;
    }

    /// <summary>Solange das gilt, liest ImGui den hergerichteten Text statt der Zwischenablage.</summary>
    public readonly ref struct Scope
    {
        private readonly void* before;

        internal Scope(void* before) => this.before = before;

        public void Dispose()
        {
            if (before is not null)
                ImGui.GetIO().Handle->GetClipboardTextFn = before;
        }
    }
}
