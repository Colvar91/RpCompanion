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
/// <param name="narrow">Wo Arial Narrow oder ihr Ersatz liegt.</param>
/// <param name="chosen">Welche Schrift eingestellt ist.</param>
/// <param name="tabSizes">Die Größen aller Tabs; sie bleiben geladen, auch wenn der Tab gerade nicht zu sehen ist.</param>
public sealed class ChatFonts(
    IUiBuilder uiBuilder,
    IDataManager data,
    IPluginLog log,
    NarrowFont narrow,
    Func<ChatFont> chosen,
    Func<IEnumerable<int>> tabSizes) : IDisposable
{
    /// <summary>Kleinste und größte wählbare Größe in Pixeln; 0 steht für die Größe aus Dalamud.</summary>
    public const int MinSize = 10;
    public const int MaxSize = 48;

    // So viel größer angefordert, ist Noto Sans so hoch und breit wie die Spielschrift.
    private const float Enlarge = 1.2f;

    // So groß sind die Kleinbuchstaben von Arial Narrow so hoch wie die von Noto Sans.
    private const float NarrowSize = 0.86f;

    // Wo in der Zeile die Buchstaben stehen, wie bei der Spielschrift.
    private const float Baseline = 0.8f;

    // Die eben noch gezeigte Größe springt ein, bis die neue geladen ist.
    private const long KeepUnusedMs = 500;

    private readonly Dictionary<(int Size, ChatFont Font), LoadedFont> loaded = [];
    private Ranges? ranges;

    // Other: was neben einer lateinischen Schrift noch fehlt.
    private sealed record Ranges(ushort[] All, ushort[] Other);

    private sealed class LoadedFont(IFontHandle handle)
    {
        public IFontHandle Handle => handle;

        public long LastUsed { get; set; }
    }

    /// <summary>Zeit in Millisekunden; nur Tests stellen sie selbst.</summary>
    public Func<long> Clock { get; init; } = () => Environment.TickCount64;

    /// <summary>Statt Arial Narrow ist der Ersatz zu sehen, weil sie auf diesem PC fehlt.</summary>
    public bool ShowsSubstitute { get; private set; }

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

        if (size == 0 && choice == ChatFont.Dalamud)
            return null;

        var wanted = KeyOf(size, choice);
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
    private (int Size, ChatFont Font) KeyOf(int size, ChatFont font) =>
        (Math.Clamp(size == 0 ? DefaultSize : size, MinSize, MaxSize), font);

    /// <summary>
    /// Lädt die Größen aller Tabs auf einmal und gibt die übrigen frei. Einzeln würden sich Tabs
    /// mit verschiedenen Größen bei jedem Wechsel gegenseitig verdrängen.
    /// </summary>
    private void LoadNeeded((int Size, ChatFont Font) wanted, long now)
    {
        var needed = tabSizes()
            .Where(size => size != 0 || wanted.Font != ChatFont.Dalamud)
            .Select(size => KeyOf(size, wanted.Font))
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
            loaded[key] = new LoadedFont(Load(key.Size, key.Font));
    }

    // Dalamud ruft das im Hintergrund auf, auch erneut, wenn sich dort Schrift oder Skalierung ändern.
    private IFontHandle Load(int size, ChatFont choice) =>
        uiBuilder.FontAtlas.NewDelegateFontHandle(build => build.OnPreBuild(toolkit =>
        {
            var added = choice switch
            {
                ChatFont.ArialNarrow => TryAddNarrow(toolkit, size) || TryAddSharp(toolkit, size),
                ChatFont.NotoSans => TryAddSharp(toolkit, size),
                _ => false,
            };

            if (!added)
                toolkit.AddDalamudDefaultFont(size);
        }));

    private bool TryAddNarrow(IFontAtlasBuildToolkitPreBuild toolkit, float size)
    {
        foreach (var path in narrow.Candidates())
        {
            ImFontPtr font;
            try
            {
                var lineHeight = NarrowFont.LineHeight(File.ReadAllBytes(path));
                font = toolkit.AddFontFromFile(
                    path,
                    new SafeFontConfig { SizePx = size * NarrowSize * lineHeight, GlyphRanges = Glyphs().All });
            }
            catch (Exception ex)
            {
                log.Warning(ex, $"{Path.GetFileName(path)} konnte nicht geladen werden.");
                continue;
            }

            // Was ihr fehlt, vor allem Japanisch. Ohne die lateinischen Buchstaben, sonst gälten
            // für sie auch die Abstände, die Noto Sans zwischen einzelnen Paaren vorsieht.
            toolkit.AddDalamudAssetFont(
                DalamudAsset.NotoSansCjkRegular,
                new SafeFontConfig { SizePx = size * Enlarge, GlyphRanges = Glyphs().Other, MergeFont = font });

            ShowsSubstitute = narrow.IsSubstitute(path);
            Complete(toolkit, font, size, Path.GetFileName(path));
            return true;
        }

        return false;
    }

    private bool TryAddSharp(IFontAtlasBuildToolkitPreBuild toolkit, float size)
    {
        ImFontPtr font;
        try
        {
            font = toolkit.AddDalamudAssetFont(
                DalamudAsset.NotoSansCjkRegular,
                new SafeFontConfig { SizePx = size * Enlarge, GlyphRanges = Glyphs().All });
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Noto Sans konnte nicht geladen werden, der Chat nimmt die Schrift aus Dalamud.");
            return false;
        }

        Complete(toolkit, font, size, "Noto Sans");
        return true;
    }

    private void Complete(IFontAtlasBuildToolkitPreBuild toolkit, ImFontPtr font, float size, string name)
    {
        toolkit.Font = font;

        // Die Symbole gibt es nur in der Spielschrift, etwa die Klammern um übersetzte Begriffe.
        toolkit.AddGameSymbol(new SafeFontConfig { SizePx = size, MergeFont = font });
        toolkit.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = size * Enlarge, MergeFont = font });
        toolkit.RegisterPostBuild(() =>
        {
            FitLine(font, size, toolkit.Scale);
            log.Information($"Schrift geladen: {name}, {size} px, {font.Glyphs.Size} Zeichen.");
        });
    }

    /// <summary>
    /// Macht die Zeile so hoch wie bestellt und setzt die Buchstaben auf dieselbe Grundlinie wie
    /// bei der Spielschrift. Ihre Symbole sitzen schon richtig.
    /// </summary>
    public static void FitLine(ImFontPtr font, float size, float scale)
    {
        float Snap(float value) => MathF.Round(value * scale) / scale;

        var baseline = Snap(size * Baseline);
        var shift = baseline - Snap(font.Ascent);
        foreach (ref var glyph in font.GlyphsWrapped().DataSpan)
        {
            if (IsGameSymbol((char)glyph.Codepoint))
                continue;

            glyph.Y0 += shift;
            glyph.Y1 += shift;
        }

        font.FontSize = Snap(size);
        font.Ascent = baseline;
        font.Descent = font.FontSize - baseline;
    }

    // Diese Buchstaben haben beide schmalen Schriften selbst.
    private static bool IsLatin(char c) => c <= '\u017E';

    private static bool IsGameSymbol(char c) => c is >= '\uE000' and <= '\uF8FF';

    private Ranges Glyphs() => ranges ??= ReadGlyphs();

    /// <summary>
    /// Was in den Chat des Spiels passt, steht in dessen Schrift; dazu Buchstaben und Symbole,
    /// die Plugins schreiben könnten. Alle Zeichen von Noto Sans wären ein Vielfaches davon.
    /// </summary>
    private Ranges ReadGlyphs()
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
        return new Ranges(characters.ToGlyphRange(), characters.Where(c => !IsLatin(c)).ToGlyphRange());
    }

    public void Dispose()
    {
        foreach (var font in loaded.Values)
            font.Handle.Dispose();

        loaded.Clear();
    }
}
