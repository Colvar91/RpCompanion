using System.Text;
using System.Text.RegularExpressions;
using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Erkennt Werbung von Gil-Händlern und Carry-Anbietern. Bewusst vorsichtig: Es braucht
/// ein Verkaufswort und dazu eine Webadresse oder einen Preis in echtem Geld, damit Handel
/// um Gil und Einladungen in Etablissements durchkommen.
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
        && Normalize(text) is var plain
        && (LooksLikeGilSeller(plain) || LooksLikeCarrySeller(plain));

    /// <summary>
    /// Verkaufte Raid-Clears. Glücksspiel, Verlosungen und Discord allein reichen nicht,
    /// damit werben auch Etablissements.
    /// </summary>
    private static bool LooksLikeCarrySeller(string plain)
    {
        var carryShop = CarryShop().IsMatch(plain);

        return (carryShop || CarryOffer().IsMatch(plain))
               && (carryShop || Website().IsMatch(plain) || Discord().IsMatch(plain))
               && (CarryBait().IsMatch(plain) || Gil().IsMatch(plain) || RealMoney().IsMatch(plain));
    }

    private static bool LooksLikeGilSeller(string plain)
    {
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

    // "Ultimate / Raid / Trial Carries": der Inhalt steht direkt vor dem Angebot.
    [GeneratedRegex("(?<![a-z])(ultimate|savage|extreme|raid|trial|dungeon)s?[^a-z0-9]{1,3}(carry|carries|carrys|boosts?|boosting)(?![a-z])")]
    private static partial Regex CarryOffer();

    [GeneratedRegex("(carry|carries|boost)[a-z0-9]{0,8} ?[.,·] ?c[o0]m(?![a-z0-9])")]
    private static partial Regex CarryShop();

    [GeneratedRegex("discord ?[.,·] ?gg(?![a-z0-9])")]
    private static partial Regex Discord();

    [GeneratedRegex("(?<![a-z])(gambling|giveaways?|vip|buy|sell(ing)?|cheap|discount)(?![a-z])")]
    private static partial Regex CarryBait();

    [GeneratedRegex(@"[\s\-_*~=]+")]
    private static partial Regex Separators();

    // "3 Europeans" ist kein Preis, "3 euros" schon.
    [GeneratedRegex("[0-9] ?(usd|eur(?!op)|gbp|[$€£])|[$€£] ?[0-9]")]
    private static partial Regex RealMoney();

    [GeneratedRegex("(?<![a-z])g[i1l]l(?![a-z])|g[o0]ld")]
    private static partial Regex Gil();
}
