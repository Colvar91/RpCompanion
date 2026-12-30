using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace RpCompanion.Services;

/// <summary>
/// Die schmale Schrift, in der das Spiel die Titel seiner Fenster schreibt. Geladen wird sie erst,
/// wenn ein Fenster im Spiel-Look sie braucht.
/// </summary>
public sealed class WindowTitleFont(IUiBuilder uiBuilder) : IDisposable
{
    private IFontHandle? font;

    /// <summary>Null, solange sie lädt oder wenn ihr Zeichen fehlen, etwa in japanischen Decknamen.</summary>
    public IDisposable? Push(string text)
    {
        font ??= uiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.TrumpGothic23));
        if (!font.Available)
            return null;

        // Welche Zeichen über ASCII hinaus darin stecken, weiß nur die geladene Schrift.
        var pushed = font.Push();
        if (text.All(letter => char.IsAscii(letter) || HasGlyph(letter)))
            return pushed;

        pushed.Dispose();
        return null;
    }

    private static unsafe bool HasGlyph(char letter) => ImGui.GetFont().FindGlyphNoFallback(letter) is not null;

    public void Dispose() => font?.Dispose();
}
