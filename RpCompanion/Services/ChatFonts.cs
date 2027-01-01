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
public sealed class ChatFonts(
    IUiBuilder uiBuilder,
    IDataManager data,
    IPluginLog log,
    FontFiles files,
    Func<ChatFont> chosen,
    Func<IEnumerable<int>> tabSizes) : IDisposable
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

    // OpenDyslexic ist etwas größer und bekommt Luft zwischen den Zeilen, gemessen an der
    // Schriftgröße. Zwischen den Buchstaben hat sie von sich aus so viel, dass in den Chat wenig
    // passt; davon geht etwas ab, sie bleibt trotzdem deutlich weiter als die anderen.
    private const float DyslexicScale = 1.1f;
    private const float DyslexicLetterSpace = -0.06f;
    private const float ExtraLineSpace = 0.35f;

    // Die eben noch gezeigte Größe springt ein, bis die neue geladen ist.
    private const long KeepUnusedMs = 500;

    private readonly Dictionary<(int Size, ChatFont Font), LoadedFont> loaded = [];
    private HashSet<char>? glyphs;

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
            if (choice == ChatFont.Dalamud || !(TryAddFile(toolkit, size, choice) || TryAddSharp(toolkit, size)))
                toolkit.AddDalamudDefaultFont(size);
        }));

    private bool TryAddFile(IFontAtlasBuildToolkitPreBuild toolkit, float size, ChatFont choice)
    {
        if (files.PathOf(choice) is not { } path)
            return false;

        ImFontPtr font;
        FontFile file;
        try
        {
            file = new FontFile(File.ReadAllBytes(path));
            var sizePx = PixelsFor(file, size) * (choice == ChatFont.OpenDyslexic ? DyslexicScale : 1);
            font = choice == ChatFont.OpenDyslexic
                ? AddOpenDyslexic(toolkit, path, size, sizePx)
                : toolkit.AddFontFromFile(
                    path, new SafeFontConfig { SizePx = sizePx, GlyphRanges = Glyphs().ToGlyphRange() });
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
            new SafeFontConfig { SizePx = size * Enlarge, GlyphRanges = missing, MergeFont = font });

        Complete(toolkit, font, size, Path.GetFileName(path), choice == ChatFont.OpenDyslexic ? size * ExtraLineSpace : 0);
        return true;
    }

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
                // Anders als die Größe vergrößert Dalamud den Abstand nicht mit.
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

    private bool TryAddSharp(IFontAtlasBuildToolkitPreBuild toolkit, float size)
    {
        ImFontPtr font;
        try
        {
            font = toolkit.AddDalamudAssetFont(
                DalamudAsset.NotoSansCjkRegular,
                new SafeFontConfig { SizePx = size * Enlarge, GlyphRanges = Glyphs().ToGlyphRange() });
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Noto Sans konnte nicht geladen werden, der Chat nimmt die Schrift aus Dalamud.");
            return false;
        }

        Complete(toolkit, font, size, "Noto Sans");
        return true;
    }

    private void Complete(IFontAtlasBuildToolkitPreBuild toolkit, ImFontPtr font, float size, string name, float lineSpace = 0)
    {
        toolkit.Font = font;

        // Die Symbole gibt es nur in der Spielschrift, etwa die Klammern um übersetzte Begriffe.
        toolkit.AddGameSymbol(new SafeFontConfig { SizePx = size, MergeFont = font });
        toolkit.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = size * Enlarge, MergeFont = font });
        toolkit.RegisterPostBuild(() =>
        {
            FitLine(font, size, toolkit.Scale, lineSpace);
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
