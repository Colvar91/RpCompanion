using System.Numerics;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Stellt die Schrift des Chats in jeder Größe scharf bereit. Die Spielschrift besteht aus
/// fertigen Bildern in fünf Größen, alles dazwischen wird gestreckt und wirkt verwaschen. Noto
/// Sans, das Dalamud mitbringt, wird dagegen für jede Größe eigens gezeichnet.
/// </summary>
/// <param name="files">Wo die Schriften liegen, die nicht von Dalamud kommen.</param>
/// <param name="chosen">Welche Schrift eingestellt ist.</param>
/// <param name="tabSizes">Die Größen aller Tabs; sie bleiben geladen, auch wenn der Tab gerade nicht zu sehen ist.</param>
/// <param name="easyReading">Ob alles etwas größer und luftiger sein soll.</param>
public sealed class ChatFonts(
    IUiBuilder uiBuilder,
    IDataManager data,
    IPluginLog log,
    FontFiles files,
    Func<ChatFont> chosen,
    Func<IEnumerable<int>> tabSizes,
    Func<bool>? easyReading = null) : IDisposable
{
    /// <summary>Kleinste und größte wählbare Größe in Pixeln; 0 steht für die Größe aus Dalamud.</summary>
    public const int MinSize = 10;
    public const int MaxSize = 48;

    // So viel größer angefordert, ist Noto Sans so hoch und breit wie die Spielschrift.
    public const float Enlarge = 1.2f;

    // So hoch sind Kleinbuchstaben dann, gemessen an der Zeile. Alle Schriften richten sich danach,
    // sonst wirkte dieselbe Größe je nach Schrift größer oder kleiner.
    private const float Lowercase = 0.45f;

    // Wo in der Zeile die Buchstaben stehen, wie bei der Spielschrift.
    private const float Baseline = 0.8f;

    // "Leichter lesen" macht jede Schrift etwas größer und gibt ihr Luft zwischen Buchstaben und
    // Zeilen, gemessen an der Schriftgröße.
    private const float EasyScale = 1.1f;
    private const float EasyLetterSpace = 0.05f;
    private const float EasyLineSpace = 0.35f;

    // OpenDyslexic hat zwischen den Buchstaben von sich aus so viel, dass in den Chat wenig passt.
    // Davon geht immer etwas ab; sie bleibt trotzdem deutlich weiter als die anderen.
    private const float DyslexicLetterSpace = -0.06f;

    // Die eben noch gezeigte Größe springt ein, bis die neue geladen ist.
    private const long KeepUnusedMs = 500;

    private readonly Dictionary<FontKey, LoadedFont> loaded = [];
    private HashSet<char>? glyphs;

    private readonly record struct FontKey(int Size, ChatFont Font, bool Easy);

    private sealed class LoadedFont(IFontHandle handle)
    {
        public IFontHandle Handle => handle;

        public long LastUsed { get; set; }
    }

    /// <summary>Zeit in Millisekunden; nur Tests stellen sie selbst.</summary>
    public Func<long> Clock { get; init; } = () => Environment.TickCount64;

    /// <summary>Die Größe, die 0 bedeutet.</summary>
    public int DefaultSize => (int)MathF.Round(uiBuilder.FontDefaultSizePx);

    /// <summary>
    /// Aktiviert die Größe bis zum Dispose des Rückgabewerts. Wird sie noch geladen, gilt so
    /// lange die ähnlichste; null lässt die Schrift, wie sie ist.
    /// </summary>
    public IDisposable? Push(int size)
    {
        // Wer in Dalamud eine eigene Schrift gewählt hat, bekommt sie auch hier: Sie ist scharf.
        var choice = chosen();
        if (choice == ChatFont.NotoSans && IsScalable(uiBuilder.DefaultFontSpec))
            choice = ChatFont.Dalamud;

        var easy = easyReading?.Invoke() == true;
        if (size == 0 && choice == ChatFont.Dalamud && !easy)
            return null;

        var wanted = KeyOf(size, choice, easy);
        var now = Clock();
        if (!loaded.ContainsKey(wanted))
            LoadNeeded(wanted, now);

        var font = loaded[wanted];
        font.LastUsed = now;
        if (!font.Handle.Available)
        {
            font = loaded
                .Where(other => other.Value.Handle.Available)
                .OrderBy(other => Math.Abs(other.Key.Size - wanted.Size))
                .Select(other => other.Value)
                .FirstOrDefault();

            if (font is null)
                return null;

            font.LastUsed = now;
        }

        return font.Handle.Push();
    }

    private static bool IsScalable(IFontSpec spec) =>
        spec is SingleFontSpec { FontId: not (GameFontAndFamilyId or DalamudDefaultFontAndFamilyId) };

    // Wer die Größe von Dalamud ausdrücklich wählt, braucht sie nicht ein zweites Mal.
    private FontKey KeyOf(int size, ChatFont font, bool easy) =>
        new(Math.Clamp(size == 0 ? DefaultSize : size, MinSize, MaxSize), font, easy);

    /// <summary>
    /// Lädt die Größen aller Tabs auf einmal und gibt die übrigen frei. Einzeln würden sich Tabs
    /// mit verschiedenen Größen bei jedem Wechsel gegenseitig verdrängen.
    /// </summary>
    private void LoadNeeded(FontKey wanted, long now)
    {
        var needed = tabSizes()
            .Where(size => size != 0 || wanted.Font != ChatFont.Dalamud || wanted.Easy)
            .Select(size => KeyOf(size, wanted.Font, wanted.Easy))
            .Append(wanted)
            .ToHashSet();

        // Sonst baute Dalamud alles nach jeder einzelnen Änderung neu.
        using var together = uiBuilder.FontAtlas.SuppressAutoRebuild();

        foreach (var (key, font) in loaded.ToList())
        {
            if (needed.Contains(key) || now - font.LastUsed <= KeepUnusedMs)
                continue;

            font.Handle.Dispose();
            loaded.Remove(key);
        }

        foreach (var key in needed.Where(key => !loaded.ContainsKey(key)))
            loaded[key] = new LoadedFont(Load(key));
    }

    // Dalamud ruft das im Hintergrund auf, auch erneut, wenn sich dort Schrift oder Skalierung ändern.
    private IFontHandle Load(FontKey key) =>
        uiBuilder.FontAtlas.NewDelegateFontHandle(build => build.OnPreBuild(toolkit =>
        {
            if (key.Font == ChatFont.Dalamud || !(TryAddFile(toolkit, key) || TryAddSharp(toolkit, key)))
                AddFromDalamud(toolkit, key);
        }));

    private static void AddFromDalamud(IFontAtlasBuildToolkitPreBuild toolkit, FontKey key)
    {
        if (!key.Easy)
        {
            toolkit.AddDalamudDefaultFont(key.Size);
            return;
        }

        var larger = MathF.Round(key.Size * EasyScale);
        var font = toolkit.AddDalamudDefaultFont(larger);
        toolkit.RegisterPostBuild(
            () => AddLineSpace(font, key.Size * (1 + EasyLineSpace) - larger, toolkit.Scale));
    }

    private bool TryAddFile(IFontAtlasBuildToolkitPreBuild toolkit, FontKey key)
    {
        var (size, choice, easy) = key;
        if (files.PathOf(choice) is not { } path)
            return false;

        ImFontPtr font;
        FontFile file;
        try
        {
            file = new FontFile(File.ReadAllBytes(path));
            var sizePx = PixelsFor(file, size) * ScaleOf(easy);
            font = choice == ChatFont.OpenDyslexic
                ? AddOpenDyslexic(toolkit, path, size, sizePx)
                : toolkit.AddFontFromFile(
                    path,
                    new SafeFontConfig
                    {
                        SizePx = sizePx, GlyphRanges = Glyphs().ToGlyphRange(), GlyphExtraSpacing = LetterSpace(toolkit, key),
                    });
        }
        catch (Exception ex)
        {
            log.Warning(ex, $"{Path.GetFileName(path)} konnte nicht geladen werden, der Chat nimmt Noto Sans.");
            return false;
        }

        // Was ihr fehlt oder misslungen ist, vor allem Japanisch. Nur das: Sonst gälten auch für ihre eigenen
        // Buchstaben die Abstände, die Noto Sans zwischen einzelnen Paaren vorsieht.
        var missing = Glyphs().Where(c => IsFlawed(choice, c) || !file.Characters.Contains(c)).ToGlyphRange();
        toolkit.AddDalamudAssetFont(
            DalamudAsset.NotoSansCjkRegular,
            new SafeFontConfig { SizePx = size * Enlarge * ScaleOf(easy), GlyphRanges = missing, MergeFont = font });

        Complete(toolkit, font, key, Path.GetFileName(path));
        return true;
    }

    private static float ScaleOf(bool easy) => easy ? EasyScale : 1;

    // Anders als die Größe vergrößert Dalamud den Abstand nicht mit.
    private static Vector2 LetterSpace(IFontAtlasBuildToolkitPreBuild toolkit, FontKey key) =>
        new(key.Easy ? MathF.Round(key.Size * toolkit.Scale * EasyLetterSpace) : 0, 0);

    /// <summary>Nur Buchstaben rücken zusammen; Ziffern, Satzzeichen und das schmale ß klebten sonst aneinander.</summary>
    private ImFontPtr AddOpenDyslexic(IFontAtlasBuildToolkitPreBuild toolkit, string path, float size, float sizePx)
    {
        var usable = Glyphs().Where(c => !IsFlawed(ChatFont.OpenDyslexic, c)).ToLookup(c => char.IsLetter(c) && c != 'ß');
        var font = toolkit.AddFontFromFile(
            path,
            new SafeFontConfig
            {
                SizePx = sizePx,
                GlyphRanges = ExactRanges(usable[true]),
                GlyphExtraSpacing = new Vector2(MathF.Round(size * toolkit.Scale * DyslexicLetterSpace), 0),
            });
        toolkit.AddFontFromFile(
            path, new SafeFontConfig { SizePx = sizePx, GlyphRanges = ExactRanges(usable[false]), MergeFont = font });
        return font;
    }

    /// <summary>
    /// Genau diese Zeichen, als Paare aus erstem und letztem, am Ende eine Null. ToGlyphRange aus Dalamud
    /// nimmt hinter jedem Bereich ein Zeichen zu viel mit.
    /// </summary>
    public static ushort[] ExactRanges(IEnumerable<char> characters)
    {
        var ranges = new List<ushort>();
        foreach (var c in characters.Order())
        {
            if (ranges.Count > 0 && ranges[^1] == c - 1)
                ranges[^1] = c;
            else
                ranges.AddRange([c, c]);
        }

        return [.. ranges, 0];
    }

    /// <summary>
    /// Zeichen, die in einer Schrift falsch aussehen: In OpenDyslexic ist das deutsche „ unten nur
    /// ein einzelnes Komma.
    /// </summary>
    public static bool IsFlawed(ChatFont font, char c) => font == ChatFont.OpenDyslexic && c == '„';

    /// <summary>So groß anfordern, damit die Schrift neben den anderen gleich groß wirkt.</summary>
    public static float PixelsFor(FontFile file, float size) =>
        size * Lowercase / file.LowercaseHeight * file.LineHeight;

    private bool TryAddSharp(IFontAtlasBuildToolkitPreBuild toolkit, FontKey key)
    {
        ImFontPtr font;
        try
        {
            font = toolkit.AddDalamudAssetFont(
                DalamudAsset.NotoSansCjkRegular,
                new SafeFontConfig
                {
                    SizePx = key.Size * Enlarge * ScaleOf(key.Easy), GlyphRanges = Glyphs().ToGlyphRange(),
                    GlyphExtraSpacing = LetterSpace(toolkit, key),
                });
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Noto Sans konnte nicht geladen werden, der Chat nimmt die Schrift aus Dalamud.");
            return false;
        }

        Complete(toolkit, font, key, "Noto Sans");
        return true;
    }

    private void Complete(IFontAtlasBuildToolkitPreBuild toolkit, ImFontPtr font, FontKey key, string name)
    {
        float size = key.Size;
        toolkit.Font = font;

        // Die Symbole gibt es nur in der Spielschrift, etwa die Klammern um übersetzte Begriffe.
        toolkit.AddGameSymbol(new SafeFontConfig { SizePx = size, MergeFont = font });
        toolkit.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = size * Enlarge, MergeFont = font });
        toolkit.RegisterPostBuild(() =>
        {
            FitLine(font, size, toolkit.Scale, key.Easy ? size * EasyLineSpace : 0);
            log.Information($"Schrift geladen: {name}, {size} px, {font.Glyphs.Size} Zeichen.");
        });
    }

    /// <summary>
    /// Macht die Zeile so hoch wie bestellt und setzt die Buchstaben auf dieselbe Grundlinie wie
    /// bei der Spielschrift. Ihre Symbole sitzen schon richtig.
    /// </summary>
    /// <param name="extra">So viel höher wird die Zeile, je zur Hälfte über und unter den Buchstaben.</param>
    public static void FitLine(ImFontPtr font, float size, float scale, float extra = 0)
    {
        float Snap(float value) => MathF.Round(value * scale) / scale;

        var above = Snap(extra / 2);
        var baseline = Snap(size * Baseline) + above;
        var shift = baseline - Snap(font.Ascent);
        foreach (ref var glyph in font.GlyphsWrapped().DataSpan)
        {
            var down = IsGameSymbol((char)glyph.Codepoint) ? above : shift;
            glyph.Y0 += down;
            glyph.Y1 += down;
        }

        font.FontSize = Snap(size + extra);
        font.Ascent = baseline;
        font.Descent = font.FontSize - baseline;
    }

    /// <summary>Mehr Platz über und unter einer Schrift, die sonst bleibt, wie Dalamud sie gebaut hat.</summary>
    private static void AddLineSpace(ImFontPtr font, float extra, float scale)
    {
        var above = MathF.Round(extra / 2 * scale) / scale;
        foreach (ref var glyph in font.GlyphsWrapped().DataSpan)
        {
            glyph.Y0 += above;
            glyph.Y1 += above;
        }

        font.FontSize = MathF.Round((font.FontSize + extra) * scale) / scale;
        font.Ascent += above;
    }

    private static bool IsGameSymbol(char c) => c is >= '\uE000' and <= '\uF8FF';

    private HashSet<char> Glyphs() => glyphs ??= ReadGlyphs();

    /// <summary>
    /// Was in den Chat des Spiels passt, steht in dessen Schrift; dazu Buchstaben und Symbole,
    /// die Plugins schreiben könnten. Alle Zeichen von Noto Sans wären ein Vielfaches davon.
    /// </summary>
    private HashSet<char> ReadGlyphs()
    {
        (int First, int Last)[] always =
            [(0x20, 0x52F), (0x1E00, 0x1EFF), (0x2000, 0x2BFF), (0x3000, 0x30FF), (0xFF00, 0xFFEF)];
        var characters = always
            .SelectMany(range => Enumerable.Range(range.First, range.Last - range.First + 1))
            .Select(code => (char)code)
            .ToHashSet();

        if (data.GetFile("common/font/AXIS_12.fdt") is { } file)
            characters.UnionWith(new FdtReader(file.Data).Glyphs.Select(glyph => glyph.Char).Where(c => c >= ' '));

        characters.RemoveWhere(IsGameSymbol);
        return characters;
    }

    public void Dispose()
    {
        foreach (var font in loaded.Values)
            font.Handle.Dispose();

        loaded.Clear();
    }
}
