using System.Text;

namespace RpCompanion.Models;

/// <summary>Wie <see cref="string.Normalize()"/>, aber ohne Ausnahme bei Zeichen, die es in Unicode nicht gibt.</summary>
public static class Normalizing
{
    /// <summary>Der Text in dieser Form; ist er kaputt, bleibt er, wie er ist.</summary>
    public static string NormalizedTo(this string text, NormalizationForm form)
    {
        try
        {
            return text.Normalize(form);
        }
        catch (ArgumentException)
        {
            return text;
        }
    }
}
