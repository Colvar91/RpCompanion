using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>In welchen Dateien die mitgelieferten Schriften stehen. Noto Sans bringt Dalamud mit.</summary>
/// <param name="folder">Ordner der Schriften.</param>
public sealed class FontFiles(string folder)
{
    /// <summary>Null, wenn die Schrift von Dalamud kommt.</summary>
    public string? PathOf(ChatFont font) => FileName(font) is { } file ? Path.Combine(folder, file) : null;

    private static string? FileName(ChatFont font) => font switch
    {
        ChatFont.AtkinsonHyperlegible => "AtkinsonHyperlegibleNext-Regular.ttf",
        ChatFont.OpenSans => "OpenSans-Regular.ttf",
        ChatFont.FiraSans => "FiraSans-Regular.ttf",
        ChatFont.RobotoCondensed => "RobotoCondensed-Regular.ttf",
        ChatFont.Gelasio => "Gelasio-Regular.ttf",
        ChatFont.OpenDyslexic => "OpenDyslexic-Regular.otf",
        _ => null,
    };
}
