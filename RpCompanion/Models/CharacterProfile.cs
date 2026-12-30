using System.Globalization;
using System.Text;

namespace RpCompanion.Models;

// Alle Aufzählungen hier werden mit ihrem Namen gespeichert und weitergegeben: Die Reihenfolge
// darf sich ändern, umbenannt werden sie nicht mehr.

/// <summary>Kurze Angaben zur Figur, in der Reihenfolge, in der sie im Profil stehen.</summary>
public enum ProfileField
{
    Race,
    Occupation,
    Age,
    Pronouns,
    Height,
    Build,
    Eyes,
    Hair,
    Origin,
    Residence,
    Deity,
    Relationship,
}

/// <summary>Die langen Texte.</summary>
public enum ProfileSection
{
    Appearance,
    Personality,
    Story,
}

/// <summary>Ein Wesenszug zwischen zwei Gegensätzen, etwa sanft und brutal.</summary>
public enum ProfileTrait
{
    Order,
    Sociability,
    Forgiveness,
    Selflessness,
    Honesty,
    Gentleness,
    Reason,
    Caution,
    Restraint,
    Courage,
}

/// <summary>Ob man gerade spielt.</summary>
public enum RoleplayStatus
{
    /// <summary>Keine Angabe.</summary>
    None,
    InCharacter,

    /// <summary>Man darf einen gern ansprechen.</summary>
    OpenForContact,
    OutOfCharacter,
}

/// <summary>Etwas, das man der Figur sofort ansieht, etwa eine Narbe oder ein Wappen.</summary>
public sealed class ProfileGlance
{
    /// <summary>Nummer des Symbols, siehe <see cref="ProfileIcons"/>.</summary>
    public int Icon { get; set; } = ProfileIcons.Default;

    public string Title { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Text);
}

/// <summary>Ein Rollenspiel-Profil: was andere über die Figur erfahren sollen.</summary>
public sealed class CharacterProfile
{
    // In Bytes, wie die Textfelder von ImGui zählen. Japanische Zeichen brauchen drei, sagen
    // dafür aber auch mehr.
    public const int NameLimit = 80;
    public const int TitleLimit = 120;
    public const int FieldLimit = 120;
    public const int StatusTextLimit = 500;
    public const int GlanceTitleLimit = 80;
    public const int GlanceTextLimit = 400;
    public const int SectionLimit = 5000;

    public const int MaxGlances = 5;

    /// <summary>So weit reicht ein Wesenszug in beide Richtungen; 0 heißt: keine Angabe.</summary>
    public const int TraitReach = 5;

    /// <summary>Wie die Figur heißt; leer, solange der Name des Charakters genügt.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Titel oder Beiname, steht unter dem Namen.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Die Farbe des Namens als 0xRRGGBB; null für die übliche.</summary>
    public int? Color { get; set; }

    public RoleplayStatus Status { get; set; }

    /// <summary>Was die Figur gerade tut oder wie sie wirkt.</summary>
    public string Currently { get; set; } = string.Empty;

    /// <summary>Was nicht die Figur betrifft, sondern wer sie spielt.</summary>
    public string OutOfCharacter { get; set; } = string.Empty;

    public Dictionary<ProfileField, string> Fields { get; } = [];

    /// <summary>Negativ neigt zum linken Gegensatz, positiv zum rechten.</summary>
    public Dictionary<ProfileTrait, int> Traits { get; } = [];

    public List<ProfileGlance> Glances { get; } = [];

    public Dictionary<ProfileSection, string> Sections { get; } = [];

    /// <summary>Es steht noch nichts darin, das jemand lesen könnte.</summary>
    public bool IsEmpty =>
        Blank(Name) && Blank(Title) && Blank(Currently) && Blank(OutOfCharacter) && Status == RoleplayStatus.None
        && Fields.Values.All(Blank) && Sections.Values.All(Blank)
        && Traits.Values.All(value => value == 0) && Glances.All(glance => glance.IsEmpty);

    public string Field(ProfileField field) => Fields.GetValueOrDefault(field, string.Empty);

    public string Section(ProfileSection section) => Sections.GetValueOrDefault(section, string.Empty);

    public int Trait(ProfileTrait trait) => Traits.GetValueOrDefault(trait);

    /// <summary>Der Name im Profil, sonst der des Charakters.</summary>
    public string NameOr(string characterName) => Blank(Name) ? characterName : Name.Trim();

    public CharacterProfile Copy() => ProfileJson.Read(ProfileJson.Write(this));

    /// <summary>Kürzt auf so viele Bytes, ohne ein Zeichen zu zerteilen.</summary>
    public static string Clip(string text, int bytes)
    {
        if (Encoding.UTF8.GetByteCount(text) <= bytes)
            return text;

        var used = 0;
        var end = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            used += rune.Utf8SequenceLength;
            if (used > bytes)
                break;

            end += rune.Utf16SequenceLength;
        }

        return text[..end];
    }

    /// <summary>
    /// Fremder Text, wie er angezeigt werden darf: ohne Steuerzeichen und ohne unsichtbare, die
    /// etwa die Schreibrichtung umkehren.
    /// </summary>
    public static string Clean(string text, int bytes, bool multiline = false)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var letter in text.ReplaceLineEndings("\n"))
        {
            if (letter == '\n' && multiline)
                clean.Append(letter);
            else if (char.IsControl(letter))
                clean.Append(' ');
            else if (char.GetUnicodeCategory(letter) != UnicodeCategory.Format)
                clean.Append(letter);
        }

        return Clip(clean.ToString().Trim(), bytes);
    }

    private static bool Blank(string text) => string.IsNullOrWhiteSpace(text);
}
