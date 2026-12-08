using System.Text;
using System.Text.RegularExpressions;
using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Erkennt Werbung von Gil-Händlern. Bewusst vorsichtig: Es braucht ein Verkaufswort
/// und dazu eine Webadresse oder einen Preis in echtem Geld, damit Handel um Gil und
/// Einladungen in Etablissements durchkommen.
/// </summary>
public static partial class AdvertFilter
{
    // Zeichen der Spielschrift, mit denen Händler Buchstaben und Ziffern tarnen.
    private const char BoxedA = (char)0xE071;
    private const char BoxedZ = (char)0xE08A;
    private const char BoxedZero = (char)0xE08F;
    private const char BoxedNine = (char)0xE098;

    /// <summary>Nur Kanäle, in die Fremde schreiben können.</summary>
    public static bool IsAdvert(XivChatType type, string text) =>
        type is XivChatType.Say or XivChatType.Yell or XivChatType.Shout or XivChatType.CustomEmote
            or XivChatType.TellIncoming or XivChatType.NoviceNetwork
        && LooksLikeGilSeller(text);

    private static bool LooksLikeGilSeller(string text)
    {
        var plain = Normalize(text);

        var offers = Offer().Matches(plain).Select(match => match.Value).Distinct().Count();
        if (offers == 0)
            return false;

        var goldShop = GoldShop().IsMatch(Separators().Replace(plain, string.Empty));
        var website = goldShop || Website().IsMatch(plain);
        var money = RealMoney().IsMatch(plain);
        var gil = goldShop || Gil().IsMatch(plain);

        return (website && money) || (website && gil && offers >= 2) || (gil && money);
    }

    /// <summary>Macht übliche Tarnungen rückgängig: Sonderschriften, "Gi|", "e'UR".</summary>
    private static string Normalize(string text)
    {
        var plain = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            switch (c)
            {
                case >= BoxedA and <= BoxedZ:
                    plain.Append((char)('a' + (c - BoxedA)));
                    break;
                case >= BoxedZero and <= BoxedNine:
                    plain.Append((char)('0' + (c - BoxedZero)));
                    break;
                case '\'' or '’' or '`' or '´':
                    break;
                case '|':
                    plain.Append('l');
                    break;
                default:
                    plain.Append(c);
                    break;
            }
        }

        var result = plain.ToString();
        try
        {
            // Löst vollbreite und eingekreiste Buchstaben auf.
            result = result.Normalize(NormalizationForm.FormKC);
        }
        catch (ArgumentException)
        {
            // Kaputte Zeichenfolge: dann eben ohne.
        }

        return result.ToLowerInvariant();
    }

    [GeneratedRegex("buy|sell|cheap|stock|discount|coupon|delivery|fast|[0-9] ?min")]
    private static partial Regex Offer();

    [GeneratedRegex("[a-z0-9]{3,} ?[.,·] ?c[o0]m(?![a-z0-9])")]
    private static partial Regex Website();

    // Auch gesperrt geschrieben: "X Y Z G O L D . C O M".
    [GeneratedRegex("(g[o0]ld|g[i1]l|mmo)[a-z0-9]{0,8}[.,·]c[o0]m")]
    private static partial Regex GoldShop();

    [GeneratedRegex(@"[\s\-_*~=]+")]
    private static partial Regex Separators();

    [GeneratedRegex("[0-9] ?(usd|eur|gbp|[$€£])|[$€£] ?[0-9]")]
    private static partial Regex RealMoney();

    [GeneratedRegex("(?<![a-z])g[i1l]l(?![a-z])|g[o0]ld")]
    private static partial Regex Gil();
}
