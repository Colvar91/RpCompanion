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
        if (!text.All(char.IsAscii))
            return null;

        font ??= uiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.TrumpGothic23));
        return font.Available ? font.Push() : null;
    }

    public void Dispose() => font?.Dispose();
}
