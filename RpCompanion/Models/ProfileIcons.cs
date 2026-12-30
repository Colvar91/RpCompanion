using Dalamud.Interface;

namespace RpCompanion.Models;

/// <summary>
/// Die Symbole für "Auf einen Blick". Weitergegeben wird nur die Nummer; was nicht in dieser
/// Liste steht, wird durch den Stern ersetzt.
/// </summary>
public static class ProfileIcons
{
    public const int Default = (int)FontAwesomeIcon.Star;

    public static readonly IReadOnlyList<FontAwesomeIcon> All =
    [
        // Aussehen und Auftreten
        FontAwesomeIcon.Star, FontAwesomeIcon.Eye, FontAwesomeIcon.Glasses, FontAwesomeIcon.Mask,
        FontAwesomeIcon.Tshirt, FontAwesomeIcon.HatWizard, FontAwesomeIcon.Crown, FontAwesomeIcon.Ring,
        FontAwesomeIcon.Gem, FontAwesomeIcon.BandAid, FontAwesomeIcon.Crutch, FontAwesomeIcon.Wheelchair,
        FontAwesomeIcon.Blind, FontAwesomeIcon.Deaf, FontAwesomeIcon.Smoking, FontAwesomeIcon.CommentDots,

        // Beruf und Besitz
        FontAwesomeIcon.ShieldAlt, FontAwesomeIcon.Khanda, FontAwesomeIcon.Crosshairs, FontAwesomeIcon.FistRaised,
        FontAwesomeIcon.Hammer, FontAwesomeIcon.Broom, FontAwesomeIcon.Briefcase, FontAwesomeIcon.Coins,
        FontAwesomeIcon.BalanceScale, FontAwesomeIcon.Gavel, FontAwesomeIcon.Key, FontAwesomeIcon.Lock,
        FontAwesomeIcon.Book, FontAwesomeIcon.BookDead, FontAwesomeIcon.Scroll, FontAwesomeIcon.PenNib,
        FontAwesomeIcon.Palette, FontAwesomeIcon.Music, FontAwesomeIcon.Guitar, FontAwesomeIcon.Drum,
        FontAwesomeIcon.TheaterMasks, FontAwesomeIcon.UserSecret, FontAwesomeIcon.Dice, FontAwesomeIcon.Bomb,
        FontAwesomeIcon.Flask, FontAwesomeIcon.MortarPestle, FontAwesomeIcon.Anchor, FontAwesomeIcon.Ship,
        FontAwesomeIcon.Compass, FontAwesomeIcon.Map, FontAwesomeIcon.Hiking, FontAwesomeIcon.Campground,
        FontAwesomeIcon.Beer, FontAwesomeIcon.WineGlassAlt, FontAwesomeIcon.Utensils, FontAwesomeIcon.Coffee,

        // Natur, Magie und Stimmung
        FontAwesomeIcon.Heart, FontAwesomeIcon.HandHoldingHeart, FontAwesomeIcon.Handshake, FontAwesomeIcon.Users,
        FontAwesomeIcon.Magic, FontAwesomeIcon.Fire, FontAwesomeIcon.Water, FontAwesomeIcon.Snowflake,
        FontAwesomeIcon.Bolt, FontAwesomeIcon.Wind, FontAwesomeIcon.Sun, FontAwesomeIcon.Moon,
        FontAwesomeIcon.Meteor, FontAwesomeIcon.Mountain, FontAwesomeIcon.Tree, FontAwesomeIcon.Leaf,
        FontAwesomeIcon.Seedling, FontAwesomeIcon.Feather, FontAwesomeIcon.Dove, FontAwesomeIcon.Crow,
        FontAwesomeIcon.Cat, FontAwesomeIcon.Dog, FontAwesomeIcon.Horse, FontAwesomeIcon.Fish,
        FontAwesomeIcon.Frog, FontAwesomeIcon.Spider, FontAwesomeIcon.Dragon, FontAwesomeIcon.Paw,
        FontAwesomeIcon.Skull, FontAwesomeIcon.Bone, FontAwesomeIcon.Ghost, FontAwesomeIcon.PrayingHands,
    ];

    private static readonly HashSet<int> Known = [.. All.Select(icon => (int)icon)];

    public static int Valid(int icon) => Known.Contains(icon) ? icon : Default;
}
