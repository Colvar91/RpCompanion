using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>
/// Zeigt ein Profil: das eigene oder das einer anderen Person. Bei anderen stehen in einem
/// zweiten Reiter die eigenen Notizen, auch wenn man von ihnen kein Profil hat.
/// </summary>
public sealed class ProfileWindow : FramedWindow
{
    // So lange bleibt der Haken nach dem Kopieren stehen.
    private const long CopiedMs = 2500;

    private readonly Configuration configuration;
    private readonly ProfileStore store;
    private readonly NameMask mask;
    private readonly ChatFonts fonts;
    private readonly SettingsFonts nameFonts;
    private readonly ChatScreenAreas areas;
    private readonly Func<LoggedInCharacter?> character;
    private readonly Func<bool> isVisible;
    private readonly WrappedTextBox notes = new();

    private (string Name, string? World)? person;
    private long copiedAt = long.MinValue / 2;

    // Nach dem Wechsel zu einer anderen Person wieder oben anfangen.
    private bool switched;

    public ProfileWindow(
        Configuration configuration,
        ProfileStore store,
        NameMask mask,
        ChatFonts fonts,
        SettingsFonts nameFonts,
        WindowTitleFont titleFont,
        ChatScreenAreas areas,
        Func<LoggedInCharacter?> character,
        Func<bool> isVisible)
        : base("RP Profile###RpCompanionProfile", titleFont)
    {
        this.configuration = configuration;
        this.store = store;
        this.mask = mask;
        this.fonts = fonts;
        this.nameFonts = nameFonts;
        this.areas = areas;
        this.character = character;
        this.isVisible = isVisible;

        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        Size = new Vector2(430, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(300, 260),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    /// <summary>Öffnet die Seite zum Bearbeiten, das Verzeichnis oder ein Flüstergespräch; setzt das Plugin.</summary>
    public Action Edit { get; set; } = () => { };

    public Action OpenDirectory { get; set; } = () => { };

    public Action<string, string?> Whisper { get; set; } = (_, _) => { };

    public void Show(string name, string? world)
    {
        world = world is { Length: > 0 } ? world : null;
        switched = person != (name, world);
        person = (name, world);
        IsOpen = true;
        BringToFront();
    }

    /// <summary>Ob gerade das Profil dieser Person zu sehen ist.</summary>
    public bool Shows(string name, string? world) => IsOpen && person == (name, world is { Length: > 0 } ? world : null);

    public void ShowOwn()
    {
        if (character() is { } me)
            Show(me.Name, me.World);
    }

    /// <summary>Beim Ausloggen: Der nächste Charakter soll nichts davon sehen.</summary>
    public void Reset()
    {
        store.Save();
        person = null;
        IsOpen = false;
    }

    public override bool DrawConditions() => person is not null && isVisible();

    protected override Look Look => configuration.ChatLook();

    // Wer das Fenster schließt, während er noch in den Notizen schreibt, verlässt das Feld nicht.
    public override void OnClose() => store.Save();

    public override void PreDraw()
    {
        // Im Spiel-Look zeichnet Draw den Hintergrund selbst.
        BgAlpha = configuration.GameLook ? 0 : null;
        base.PreDraw();
    }

    public override void Draw()
    {
        if (person is not { } shown)
            return;

        ChatWindow.ReportArea(areas, "profile");
        using var font = fonts.Push(0);
        mask.Enabled = configuration.HideNames;

        var me = character() is { } own && own.Is(shown.Name, shown.World) ? own : null;
        var entry = me is null ? store.Book.Find(shown.Name, shown.World) : null;
        var profile = me is null ? entry?.Profile : store.Book.ActiveOf(me.ContentId)?.Profile;
        if (Theme.GameLook)
            DrawGameHeader(shown.Name, shown.World, me);
        else
            DrawHeader(shown.Name, shown.World, me);

        if (me is not null)
        {
            DrawPage(profile, shown.Name, null, isOwn: true);
            return;
        }

        using var id = ImRaii.PushId($"{shown.Name}@{shown.World}");
        using var tabs = ImRaii.TabBar("##tabs");
        if (!tabs.Success)
            return;

        using (var tab = ImRaii.TabItem(L.ProfileTab))
        {
            if (tab.Success)
                DrawPage(profile, shown.Name, entry, isOwn: false);
        }

        using (var tab = ImRaii.TabItem(L.NotesTab))
        {
            if (tab.Success)
                DrawNotes(shown.Name, shown.World, entry);
        }
    }

    // ---- Kopf ----

    private string FullName(string name, string? world) =>
        mask.Enabled ? mask.Name(name)
        : configuration.ShowWorldNames && world is not null ? $"{name} ({world})"
        : name;

    private void DrawHeader(string name, string? world, LoggedInCharacter? me)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = ImGui.GetTextLineHeight() + 4 * scale;
        var count = me is null ? 2 : 3;
        var start = ImGui.GetCursorPos();
        var buttons = start.X + ImGui.GetContentRegionAvail().X - count * side - (count - 1) * ImGui.GetStyle().ItemSpacing.X;

        ImGui.SetCursorPosY(start.Y + 2 * scale);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Theme.Muted, FontAwesomeIcon.AddressCard.ToIconString());

        ImGui.SameLine();
        var from = ImGui.GetCursorScreenPos();
        var room = Math.Max(0, buttons - ImGui.GetStyle().ItemSpacing.X - ImGui.GetCursorPosX());
        ImGui.PushClipRect(from, from + new Vector2(room, side), true);
        using (ImRaii.PushColor(ImGuiCol.Text, Theme.Muted))
            ImGui.TextUnformatted(FullName(name, world));
        ImGui.PopClipRect();

        DrawButtons(new Vector2(buttons, start.Y), side, name, world, me);
        ImGui.Separator();
    }

    private void DrawGameHeader(string name, string? world, LoggedInCharacter? me)
    {
        DrawGameFrame(ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows));
        var (buttons, side, spacing) = GameButtons(me is null ? 2 : 3);
        using (ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, spacing))
            DrawButtons(buttons, side, name, world, me);

        var min = ImGui.GetWindowPos();
        var max = new Vector2(min.X + buttons.X - 6 * ImGuiHelpers.GlobalScale, min.Y + GameHeaderHeight);
        ImGui.PushClipRect(min, max, true);
        var (right, baseline) = DrawGameTitle(GameTitleStart, L.ProfileTab, GameTitle);
        DrawGameSubtitle(right + 9 * ImGuiHelpers.GlobalScale, baseline, FullName(name, world), GameSubtitle);
        ImGui.PopClipRect();
        EndGameHeader();
    }

    private void DrawButtons(Vector2 position, float side, string name, string? world, LoggedInCharacter? me)
    {
        ImGui.SetCursorPos(position);
        if (me is not null)
        {
            if (ChatTabStrip.DrawIconButton("##edit", FontAwesomeIcon.PenNib, side, false, L.EditProfile))
                Edit();

            ImGui.SameLine();
            var copied = Environment.TickCount64 - copiedAt < CopiedMs;
            if (ChatTabStrip.DrawIconButton(
                    "##code", copied ? FontAwesomeIcon.Check : FontAwesomeIcon.ShareAlt, side, copied,
                    copied ? L.CodeCopied : L.CopyCode)
                && CopyCode(store, me))
            {
                copiedAt = Environment.TickCount64;
            }
        }
        else if (ChatTabStrip.DrawIconButton("##whisper", FontAwesomeIcon.CommentDots, side, false, L.PresetName(TabPreset.Tell)))
        {
            Whisper(name, world);
        }

        ImGui.SameLine();
        if (ChatTabStrip.DrawIconButton("##close", FontAwesomeIcon.Times, side, false, null))
            IsOpen = false;
    }

    /// <summary>Legt den Code des benutzten Profils in die Zwischenablage.</summary>
    /// <returns>Falsch, wenn es noch nichts weiterzugeben gibt.</returns>
    public static bool CopyCode(ProfileStore store, LoggedInCharacter me)
    {
        if (store.Book.ActiveOf(me.ContentId)?.Profile is not { IsEmpty: false } profile || me.World.Length == 0)
            return false;

        ImGui.SetClipboardText(ProfileCode.Write(
            new SharedProfile(me.Name, me.World, DateOnly.FromDateTime(DateTime.Now), profile)));
        return true;
    }

    // ---- Profil ----

    private void DrawPage(CharacterProfile? profile, string characterName, KnownPerson? entry, bool isOwn)
    {
        if (switched)
        {
            ImGuiP.SetNextWindowScroll(Vector2.Zero);
            switched = false;
        }

        using var child = ImRaii.Child("##profile", Vector2.Zero, false, ImGuiWindowFlags.NoBackground);
        if (!child.Success)
            return;

        if (profile is not { IsEmpty: false })
        {
            DrawNothing(characterName, isOwn);
            return;
        }

        DrawNameplate(profile, characterName, entry);
        DrawGlances(profile);
        DrawParagraph(FontAwesomeIcon.HourglassHalf, L.CurrentlyLabel, profile.Currently);
        DrawFields(profile);
        DrawTraits(profile);
        foreach (var section in Enum.GetValues<ProfileSection>())
            DrawParagraph(IconOf(section), L.SectionName(section), profile.Section(section));

        DrawParagraph(FontAwesomeIcon.User, L.OutOfCharacterLabel, profile.OutOfCharacter);
        if (entry?.ProfileDate is { } date && date != default)
        {
            Gap(6);
            Wrapped(L.ProfileFrom(date.ToString("d")), Theme.Muted);
        }
    }

    private void DrawNothing(string characterName, bool isOwn)
    {
        Gap(8);
        Wrapped(isOwn ? L.OwnProfileEmpty : L.NoProfileOf(mask.Name(characterName)), Theme.Idle);
        Gap(2);
        Wrapped(isOwn ? L.OwnProfileEmptyHint : L.NoProfileHint, Theme.Muted);
        Gap(4);
        if (ImGui.Button(isOwn ? L.EditProfile : L.OpenDirectory))
            (isOwn ? Edit : OpenDirectory)();
    }

    /// <summary>Name, Titel, ob gerade gespielt wird und wie man zueinander steht.</summary>
    private void DrawNameplate(CharacterProfile profile, string characterName, KnownPerson? entry)
    {
        Gap(4);
        BigText(mask.Enabled ? mask.Name(characterName) : profile.NameOr(characterName), ProfileStyle.NameColor(profile.Color));
        if (profile.Title.Length > 0)
            Wrapped(profile.Title, Theme.Idle);

        if (profile.Status != RoleplayStatus.None)
            Dot(ProfileStyle.Of(profile.Status), L.StatusName(profile.Status));
        if (entry is { Relation: not Relation.None })
            Dot(ProfileStyle.Of(entry.Relation), L.RelationName(entry.Relation));
    }

    /// <summary>Groß in der Schrift der Überschriften; fehlen ihr Zeichen, in der des Chats.</summary>
    private void BigText(string text, Vector4 color)
    {
        using var title = nameFonts.PushTitle(text);
        var size = title is null ? 1.5f : 1f;
        var width = ImGui.GetContentRegionAvail().X;
        var position = ImGui.GetCursorScreenPos();
        ImGui.Dummy(ImGui.CalcTextSize(text, false, width / size) * size);
        ImGui.GetWindowDrawList().AddText(
            ImGui.GetFont(), ImGui.GetFontSize() * size, position, ImGui.GetColorU32(color), text, width);
    }

    private static void Dot(Vector4 color, string text)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var height = ImGui.GetTextLineHeight();
        var position = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        var center = position + new Vector2(6 * scale, height / 2 + scale);
        draw.AddCircleFilled(center, 6 * scale, ImGui.GetColorU32(color with { W = 0.25f }));
        draw.AddCircleFilled(center, 3.5f * scale, ImGui.GetColorU32(color));
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 18 * scale);
        Theme.Text(text, color);
    }

    private static void DrawGlances(CharacterProfile profile)
    {
        var glances = profile.Glances.Where(glance => !glance.IsEmpty).ToList();
        if (glances.Count == 0)
            return;

        Heading(FontAwesomeIcon.Eye, L.GlancesHeading);
        var scale = ImGuiHelpers.GlobalScale;
        var side = 34 * scale;
        foreach (var glance in glances)
        {
            var start = ImGui.GetCursorPos();
            var min = ImGui.GetCursorScreenPos();
            DrawTile(min, side, (FontAwesomeIcon)glance.Icon);

            ImGui.SetCursorPos(start + new Vector2(side + 10 * scale, 0));
            using (ImRaii.Group())
            {
                if (glance.Title.Length > 0)
                    Wrapped(glance.Title, Theme.Gold);
                if (glance.Text.Length > 0)
                    Wrapped(glance.Text);
            }

            // Kurzes endet neben dem Symbol, das nächste beginnt trotzdem erst darunter.
            var bottom = Math.Max(ImGui.GetCursorPosY(), start.Y + side + ImGui.GetStyle().ItemSpacing.Y);
            ImGui.SetCursorPos(new Vector2(start.X, bottom));
            ImGui.Dummy(Vector2.Zero);
        }
    }

    /// <summary>Ein Symbol auf einer kleinen Fläche.</summary>
    public static void DrawTile(Vector2 min, float side, FontAwesomeIcon icon, float hover = 0)
    {
        var draw = ImGui.GetWindowDrawList();
        var max = min + new Vector2(side);
        var rounding = Theme.Compact ? 0 : side / 5;
        var fill = Theme.GameLook ? Vector4.One : Theme.Accent;
        draw.AddRectFilled(min, max, ImGui.GetColorU32(fill with { W = (Theme.GameLook ? 0.08f : 0.18f) + 0.2f * hover }), rounding);
        draw.AddRect(
            min, max, ImGui.GetColorU32(Theme.Gold with { W = 0.35f + 0.4f * hover }), rounding, ImDrawFlags.None,
            ImGuiHelpers.GlobalScale);

        // Die Symbole sind verschieden breit; alle sollen in die Fläche passen.
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var text = icon.ToIconString();
        var natural = ImGui.CalcTextSize(text);
        var size = MathF.Min(1.15f, side * 0.72f / MathF.Max(natural.X, natural.Y));
        draw.AddText(
            ImGui.GetFont(), ImGui.GetFontSize() * size, min + (new Vector2(side) - natural * size) / 2,
            ImGui.GetColorU32(Theme.Gold), text);
    }

    private static void DrawFields(CharacterProfile profile)
    {
        var fields = Enum.GetValues<ProfileField>().Where(field => profile.Field(field).Length > 0).ToList();
        if (fields.Count == 0)
            return;

        Heading(FontAwesomeIcon.IdCard, L.FieldsHeading);
        var labels = fields.Max(field => ImGui.CalcTextSize(L.FieldName(field)).X) + 14 * ImGuiHelpers.GlobalScale;
        labels = Math.Min(labels, ImGui.GetContentRegionAvail().X * 0.45f);
        foreach (var field in fields)
        {
            var start = ImGui.GetCursorPosX();
            Theme.Text(L.FieldName(field), Theme.Muted);
            ImGui.SameLine(start + labels);
            Wrapped(profile.Field(field));
        }
    }

    /// <summary>Je Zeile zwei Gegensätze und dazwischen, wohin die Figur neigt.</summary>
    private static void DrawTraits(CharacterProfile profile)
    {
        var traits = Enum.GetValues<ProfileTrait>().Where(trait => profile.Trait(trait) != 0).ToList();
        if (traits.Count == 0)
            return;

        Heading(FontAwesomeIcon.BalanceScale, L.TraitsHeading);
        var width = ImGui.GetContentRegionAvail().X;
        foreach (var trait in traits)
        {
            var position = ImGui.GetCursorScreenPos();
            DrawTrait(position, width, trait, profile.Trait(trait));
            ImGui.Dummy(new Vector2(width, ImGui.GetTextLineHeight() + 2 * ImGuiHelpers.GlobalScale));
        }
    }

    /// <summary>Zeichnet einen Wesenszug; im Profil wie beim Bearbeiten gleich.</summary>
    /// <returns>Wo der Balken steht.</returns>
    public static (float Left, float Right) DrawTrait(Vector2 position, float width, ProfileTrait trait, int value, float hover = 0)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var side = Math.Clamp(WidestTrait() + 12 * scale, width * 0.32f, width * 0.4f);
        var (left, right) = (position.X + side, position.X + width - side);
        var y = position.Y + ImGui.GetTextLineHeight() / 2 + scale;
        var x = left + (right - left) * (value + CharacterProfile.TraitReach) / (2f * CharacterProfile.TraitReach);

        // Der Gegensatz, zu dem die Figur neigt, steht heller da.
        // Was nicht passt, endet kurz vor dem Balken oder am Rand.
        var name = L.TraitRight(trait);
        var gap = 10 * scale;
        Label(L.TraitLeft(trait), position.X, position.X, left - gap, value < 0);
        Label(name, Math.Max(right + gap, position.X + width - ImGui.CalcTextSize(name).X), right + gap, position.X + width + scale, value > 0);

        var thick = 2 * scale;
        var middle = (left + right) / 2;
        draw.AddRectFilled(new Vector2(left, y - thick), new Vector2(right, y + thick), Color(Theme.Muted, 0.35f), thick);
        if (value != 0)
        {
            draw.AddRectFilled(
                new Vector2(Math.Min(middle, x), y - thick), new Vector2(Math.Max(middle, x), y + thick), Color(Theme.Accent, 0.9f), thick);
        }

        draw.AddLine(new Vector2(middle, y - 5 * scale), new Vector2(middle, y + 5 * scale), Color(Theme.Muted, 0.6f), scale);
        draw.AddCircleFilled(new Vector2(x, y), (5.5f + 1.5f * hover) * scale, Color(value == 0 ? Theme.Muted : Theme.Gold, 1f));
        return (left, right);

        void Label(string text, float at, float from, float to, bool strong)
        {
            draw.PushClipRect(new Vector2(from, position.Y), new Vector2(to, position.Y + 2 * ImGui.GetTextLineHeight()), true);
            Theme.AddText(draw, new Vector2(MathF.Round(at), position.Y), Color(strong ? Theme.Gold : Theme.Muted, 1f), text);
            draw.PopClipRect();
        }

        static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });
    }

    // Damit alle Balken untereinander stehen, richten sie sich nach dem längsten Wort.
    private static float WidestTrait() => Enum.GetValues<ProfileTrait>()
        .Max(trait => Math.Max(ImGui.CalcTextSize(L.TraitLeft(trait)).X, ImGui.CalcTextSize(L.TraitRight(trait)).X));

    private static void DrawParagraph(FontAwesomeIcon icon, string title, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        Heading(icon, title);
        Wrapped(text);
    }

    public static FontAwesomeIcon IconOf(ProfileSection section) => section switch
    {
        ProfileSection.Appearance => FontAwesomeIcon.Tshirt,
        ProfileSection.Personality => FontAwesomeIcon.TheaterMasks,
        _ => FontAwesomeIcon.Book,
    };

    // ---- Notizen ----

    private void DrawNotes(string name, string? world, KnownPerson? entry)
    {
        Gap(2);

        // Ohne Welt ließe sich die Person später nicht wiederfinden.
        if (entry is null && world is null)
        {
            Wrapped(L.NotesNeedWorld, Theme.Muted);
            return;
        }

        var scale = ImGuiHelpers.GlobalScale;
        var relation = entry?.Relation ?? Relation.None;
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(L.RelationLabel);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(Math.Min(200 * scale, ImGui.GetContentRegionAvail().X));
        using (ImRaii.PushColor(ImGuiCol.Text, ProfileStyle.Of(relation)))
        using (var combo = ImRaii.Combo("##relation", L.RelationName(relation)))
        {
            if (combo.Success)
            {
                foreach (var choice in Enum.GetValues<Relation>())
                {
                    using var color = ImRaii.PushColor(ImGuiCol.Text, ProfileStyle.Of(choice));
                    if (!ImGui.Selectable(L.RelationName(choice), choice == relation))
                        continue;

                    (entry ??= store.Book.Meet(name, world!)).Relation = choice;
                    store.Save();
                }
            }
        }

        Wrapped(L.NotesHint, Theme.Muted);
        var text = entry?.Notes ?? string.Empty;
        var size = ImGui.GetContentRegionAvail();
        if (notes.Draw("##notes", ref text, KnownPerson.NotesLimit, size with { Y = Math.Max(size.Y, 60 * scale) }))
            (entry ?? store.Book.Meet(name, world!)).Notes = text;
        if (notes.Left)
            store.Save();
    }

    // ---- Bausteine ----

    private static void Heading(FontAwesomeIcon icon, string title)
    {
        Gap(8);
        var scale = ImGuiHelpers.GlobalScale;
        var position = ImGui.GetCursorScreenPos();
        var height = ImGui.GetTextLineHeight();
        var width = ImGui.GetContentRegionAvail().X;
        var draw = ImGui.GetWindowDrawList();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var symbol = icon.ToIconString();
            var size = ImGui.CalcTextSize(symbol);
            draw.AddText(position + new Vector2(9 * scale - size.X / 2, (height - size.Y) / 2), ImGui.GetColorU32(Theme.Accent), symbol);
        }

        var left = position + new Vector2(24 * scale, 0);
        Theme.AddText(draw, left, ImGui.GetColorU32(Theme.Gold), title);
        var line = new Vector2(left.X + ImGui.CalcTextSize(title).X + 10 * scale, MathF.Round(position.Y + height / 2) + 0.5f);
        if (line.X < position.X + width)
            draw.AddLine(line, new Vector2(position.X + width, line.Y), ImGui.GetColorU32(Theme.Gold with { W = 0.25f }), scale);

        ImGui.Dummy(new Vector2(width, height));
    }

    private static void Wrapped(string text, Vector4? color = null)
    {
        using var pushed = ImRaii.PushColor(ImGuiCol.Text, color ?? Vector4.One, color is not null);
        Theme.Wrapped(text);
    }

    private static void Gap(float height) => ImGui.Dummy(new Vector2(0, height * ImGuiHelpers.GlobalScale));
}
