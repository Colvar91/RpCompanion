using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// In welchen Dateien die wählbaren Schriften stehen. Alle liegen bei, außer Arial Narrow: Mitliefern
/// dürfen wir sie nicht, und Windows allein hat sie nicht, sie kommt etwa mit Office. Wo sie fehlt,
/// springt TeX Gyre Heros Condensed ein, mit fast denselben Breiten.
/// </summary>
/// <param name="bundled">Ordner der mitgelieferten Schriften.</param>
/// <param name="installed">Wo die auf dem PC installierten liegen.</param>
public sealed class FontFiles(string bundled, IEnumerable<string> installed)
{
    private const string ArialNarrow = "ARIALN.TTF";
    private const string ArialNarrowSubstitute = "texgyreheroscn-regular.otf";

    /// <summary>Für alle Benutzer installierte Schriften und die nur für diesen.</summary>
    public static IEnumerable<string> WindowsFolders =>
    [
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts"),
    ];

    /// <summary>Welche Dateien der Reihe nach in Frage kommen; keine, wenn Dalamud die Schrift mitbringt.</summary>
    public IEnumerable<string> Candidates(ChatFont font) => font switch
    {
        ChatFont.ArialNarrow => installed
            .Where(folder => folder.Length > 0)
            .Select(folder => Path.Combine(folder, ArialNarrow))
            .Where(File.Exists)
            .Append(Bundled(ArialNarrowSubstitute)),
        ChatFont.AtkinsonHyperlegible => [Bundled("AtkinsonHyperlegibleNext-Regular.ttf")],
        ChatFont.OpenSans => [Bundled("OpenSans-Regular.ttf")],
        ChatFont.FiraSans => [Bundled("FiraSans-Regular.ttf")],
        ChatFont.RobotoCondensed => [Bundled("RobotoCondensed-Regular.ttf")],
        ChatFont.Gelasio => [Bundled("Gelasio-Regular.ttf")],
        _ => [],
    };

    public static bool IsSubstitute(string path) => Path.GetFileName(path) == ArialNarrowSubstitute;

    private string Bundled(string file) => Path.Combine(bundled, file);
}
