using System.Text.RegularExpressions;

namespace RpCompanion.Models;

public static partial class PasteText
{
    /// <summary>
    /// Macht aus mehreren Zeilen eine. Das einzeilige Eingabefeld würde die Umbrüche
    /// sonst einfach weglassen und Wörter zusammenkleben.
    /// </summary>
    public static string Flatten(string text) => LineBreaks().Replace(text, " ").Trim();

    // Umbrüche samt Leerraum davor und danach.
    [GeneratedRegex(@"\s*[\r\n]+\s*")]
    private static partial Regex LineBreaks();
}
