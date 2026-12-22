using System.Text.RegularExpressions;

namespace RpCompanion.Models;

/// <summary>
/// Woran Leser ohne Plugin erkennen, dass noch ein Teil folgt. Wird als Zahl gespeichert:
/// neue Werte nur am Ende anfügen.
/// </summary>
public enum ContinuationMark
{
    /// <summary>Nichts anfügen; die Teile enden, wie geschrieben.</summary>
    None,

    /// <summary>" …" hinter jedem Teil außer dem letzten.</summary>
    Ellipsis,

    /// <summary>" →" hinter jedem Teil außer dem letzten.</summary>
    Arrow,

    /// <summary>" »" hinter jedem Teil außer dem letzten, in der Community verbreitet.</summary>
    Guillemet,

    /// <summary>" (1/3)" hinter jedem Teil, auch dem letzten.</summary>
    Numbered,
}

/// <summary>Ein Fortsetzungszeichen am Ende einer empfangenen Nachricht.</summary>
/// <param name="Length">So viele Zeichen am Ende gehören dazu, samt Leerzeichen davor.</param>
/// <param name="Index">Bei Nummern: der wievielte Teil, sonst null.</param>
/// <param name="Count">Bei Nummern: von wie vielen, sonst null.</param>
/// <param name="IsAmbiguous">"…" oder "...": steht auch sonst gern am Ende eines Satzes.</param>
public readonly record struct ContinuationTrailer(int Length, int? Index = null, int? Count = null, bool IsAmbiguous = false)
{
    public bool IsNumbered => Index is not null;

    /// <summary>Nummeriert und der letzte Teil: Danach kommt nichts mehr.</summary>
    public bool IsLast => Index is { } index && index == Count;
}

/// <summary>Schreibt und erkennt Fortsetzungszeichen.</summary>
public static partial class ContinuationMarks
{
    /// <summary>
    /// Zeichen ohne Nummer gelten erst bei so langen Teilen: Ein kurzes "Na ja …" ist
    /// ein Satz und kein Hinweis auf mehr.
    /// </summary>
    public const int SymbolPartChars = 100;

    public const int SymbolPartBytes = 200;

    /// <summary>Was hinter Teil <paramref name="index"/> von <paramref name="count"/> steht, ab 1 gezählt.</summary>
    public static string For(ContinuationMark mark, int index, int count) => mark switch
    {
        _ when count <= 1 => string.Empty,
        ContinuationMark.Numbered => $" ({index}/{count})",
        _ when index >= count => string.Empty,
        ContinuationMark.Ellipsis => " …",
        ContinuationMark.Arrow => " →",
        ContinuationMark.Guillemet => " »",
        _ => string.Empty,
    };

    /// <summary>So viel Platz braucht das Zeichen eines Teils höchstens, in Zeichen und Bytes.</summary>
    /// <param name="last">Für den letzten Teil, der nur bei Nummern eines bekommt.</param>
    /// <param name="digits">Stellen der größten Nummer.</param>
    public static (int Chars, int Bytes) Room(ContinuationMark mark, bool last, int digits)
    {
        if (mark == ContinuationMark.None || (last && mark != ContinuationMark.Numbered))
            return (0, 0);

        if (mark == ContinuationMark.Numbered)
        {
            var chars = 4 + 2 * digits;
            return (chars, chars);
        }

        var text = For(mark, 1, 2);
        return (text.Length, System.Text.Encoding.UTF8.GetByteCount(text));
    }

    /// <summary>
    /// Das Fortsetzungszeichen am Ende des Textes, auch von Hand geschriebene wie "(1/2)",
    /// "..." oder "->"; null, wenn keines dort steht.
    /// </summary>
    public static ContinuationTrailer? Find(string text)
    {
        var numbered = NumberedTrailer().Match(text);
        if (numbered.Success
            && int.TryParse(numbered.Groups["index"].ValueSpan, out var index)
            && int.TryParse(numbered.Groups["count"].ValueSpan, out var count)
            && index >= 1 && index <= count && count >= 2)
        {
            return new ContinuationTrailer(numbered.Length, index, count);
        }

        var symbol = SymbolTrailer().Match(text);
        if (!symbol.Success || symbol.Index == 0)
            return null;

        var sign = symbol.Groups[1].ValueSpan;
        return new ContinuationTrailer(symbol.Length, IsAmbiguous: sign is "…" or "...");
    }

    /// <summary>
    /// Ein Zeichen, das auf einen weiteren Teil hinweist. Ohne Nummer nur bei langen Teilen;
    /// die letzte Nummer kündigt nichts mehr an.
    /// </summary>
    /// <param name="partLength">Länge des Teils, an dessen Ende das Zeichen steht.</param>
    /// <param name="partBytes">Seine Länge in Bytes.</param>
    public static ContinuationTrailer? Announcing(string text, int partLength, int partBytes)
    {
        if (Find(text) is not { } trailer || trailer.IsLast)
            return null;

        return trailer.IsNumbered || partLength >= SymbolPartChars || partBytes >= SymbolPartBytes ? trailer : null;
    }

    // " (2/3)" oder " [2/3]" ganz am Ende.
    [GeneratedRegex(@"\s+[(\[](?<index>\d{1,2})\s*/\s*(?<count>\d{1,2})[)\]]$")]
    private static partial Regex NumberedTrailer();

    // " …", " ...", " →", " ->", " »", " >>", " +", " (c)" oder " (cont.)" ganz am Ende.
    [GeneratedRegex(@"\s+(…|\.{3}|→|->|»|>>|\+|\((?:c|cont\.?|more)\))$", RegexOptions.IgnoreCase)]
    private static partial Regex SymbolTrailer();
}
