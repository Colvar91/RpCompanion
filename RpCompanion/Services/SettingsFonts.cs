using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Die Schriften des Einstellungsfensters: Überschriften in Gelasio und jede wählbare Schrift
/// als Kostprobe. Geladen wird erst beim Öffnen und nur, was dort vorkommt.
/// </summary>
/// <param name="titles">Alle Überschriften in der jetzigen Sprache; sie bestimmen, welche Zeichen es braucht.</param>
public sealed class SettingsFonts(IUiBuilder uiBuilder, IPluginLog log, FontFiles files, Func<string> titles) : IDisposable
{
    public const int TitleSize = 27;
    public const int SampleSize = 17;

    private const string Latin = " ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,:;-&()";

    /// <summary>Womit sich Namen in den Sprachen Europas schreiben lassen.</summary>
    public static readonly string NameLetters =
        string.Concat(Enumerable.Range(0x21, 0x7F - 0x21).Concat(Enumerable.Range(0xA1, 0x180 - 0xA1)).Select(code => (char)code))
        + "–—‘’“”„…";

    // Ein eigener Satz, sonst würden die großen Schriften des Chats jedes Mal mit neu gebaut.
    private readonly Lazy<IFontAtlas> atlas = new(
        () => uiBuilder.CreateFontAtlas(FontAtlasAutoRebuildMode.Async, true, "RpCompanionSettings"));

    private readonly Dictionary<UiLanguage, IFontHandle> titleFonts = [];
    private readonly Dictionary<ChatFont, IFontHandle> samples = [];

    /// <summary>Für Überschriften; null, solange sie noch lädt.</summary>
    public IDisposable? PushTitle()
    {
        if (!titleFonts.TryGetValue(L.Current, out var font))
            titleFonts[L.Current] = font = Load(ChatFont.Gelasio, TitleSize, Latin + titles());

        return font.Available ? font.Push() : null;
    }

    /// <summary>
    /// Für Überschriften, die jemand selbst geschrieben hat; null, solange sie lädt oder wenn ihr
    /// Zeichen fehlen, etwa bei einem japanischen Namen.
    /// </summary>
    public IDisposable? PushTitle(string text)
    {
        var pushed = PushTitle();
        if (pushed is null || text.All(HasGlyph))
            return pushed;

        pushed.Dispose();
        return null;
    }

    private static unsafe bool HasGlyph(char letter) => ImGui.GetFont().FindGlyphNoFallback(letter) is not null;

    /// <summary>Um den Namen einer Schrift in ihr selbst zu zeigen; null bei der aus Dalamud.</summary>
    public IDisposable? PushSample(ChatFont choice)
    {
        if (choice == ChatFont.Dalamud)
            return null;

        if (!samples.TryGetValue(choice, out var font))
            samples[choice] = font = Load(choice, SampleSize, Latin);

        return font.Available ? font.Push() : null;
    }

    private IFontHandle Load(ChatFont choice, int size, string text) =>
        atlas.Value.NewDelegateFontHandle(build => build.OnPreBuild(toolkit =>
        {
            try
            {
                var font = Add(toolkit, choice, size, text);
                toolkit.Font = font;
                toolkit.RegisterPostBuild(() => ChatFonts.FitLine(font, size, toolkit.Scale));
            }
            catch (Exception ex)
            {
                log.Warning(ex, $"{choice} konnte für die Einstellungen nicht geladen werden.");
                toolkit.AddDalamudDefaultFont(size);
            }
        }));

    private ImFontPtr Add(IFontAtlasBuildToolkitPreBuild toolkit, ChatFont choice, int size, string text)
    {
        var characters = text.ToHashSet();
        if (files.PathOf(choice) is not { } path)
            return AddNotoSans(toolkit, size, characters, default);

        var file = new FontFile(File.ReadAllBytes(path));
        var font = toolkit.AddFontFromFile(path, new SafeFontConfig
        {
            SizePx = ChatFonts.PixelsFor(file, size),
            GlyphRanges = characters.Where(file.Characters.Contains).ToGlyphRange(),
        });

        // Japanisch hat nur Noto Sans.
        characters.ExceptWith(file.Characters);
        if (characters.Count > 0)
            AddNotoSans(toolkit, size, characters, font);

        return font;
    }

    private static ImFontPtr AddNotoSans(
        IFontAtlasBuildToolkitPreBuild toolkit, int size, IEnumerable<char> characters, ImFontPtr mergeInto) =>
        toolkit.AddDalamudAssetFont(DalamudAsset.NotoSansCjkRegular, new SafeFontConfig
        {
            SizePx = size * ChatFonts.Enlarge,
            GlyphRanges = characters.ToGlyphRange(),
            MergeFont = mergeInto,
        });

    public void Dispose()
    {
        foreach (var font in titleFonts.Values.Concat(samples.Values))
            font.Dispose();

        if (atlas.IsValueCreated)
            atlas.Value.Dispose();
    }
}
