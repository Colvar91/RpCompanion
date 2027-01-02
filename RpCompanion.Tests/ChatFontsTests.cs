using System.Reflection;
using Dalamud.Interface;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Tests;

/// <summary>Welche Schriftgrößen geladen werden und wie lange sie bleiben.</summary>
public static class ChatFontsTests
{
    private static readonly List<Handle> Loaded = [];
    private static int loads;
    private static bool slow;
    private static IFontSpec spec = null!;

    public static void Run()
    {
        Tabs();
        Slider();
        Waiting();
        OwnFont();
        Choosing();
        Files();
    }

    private static (ChatFonts Fonts, Action<long> Wait) Create(Func<IEnumerable<int>> sizes, Func<ChatFont>? font = null, Func<bool>? easy = null)
    {
        Loaded.Clear();
        loads = 0;
        slow = false;
        spec = new SingleFontSpec { FontId = new GameFontAndFamilyId(GameFontFamily.Axis), SizePx = 16 };
        long now = 1000;
        var builder = DispatchProxy.Create<IUiBuilder, Builder>();
        return (new ChatFonts(builder, null!, null!, null!, font ?? (() => ChatFont.NotoSans), sizes, easy) { Clock = () => now }, ms => now += ms);
    }

    // Wie in jedem Bild: erst das Fenster, dann die Nachrichten des Tabs.
    private static int? Frame(ChatFonts fonts, int size)
    {
        using var window = fonts.Push(0);
        using var messages = fonts.Push(size);
        return (messages as Pushed)?.Number;
    }

    private static void Tabs()
    {
        int[] sizes = [0, 20, 24, 16];
        var (fonts, wait) = Create(() => sizes);
        Frame(fonts, 0);
        Check.Equal("Schrift: alle Tabs auf einmal, 16 und Standard nur einmal", loads, 3);

        for (var i = 0; i < 12; i++)
        {
            wait(10_000);
            Frame(fonts, sizes[i % sizes.Length]);
        }

        Check.Equal("Schrift: Tabwechsel lädt nichts neu", loads, 3);
        Check.Equal("Schrift: und verwirft nichts", Loaded.Count, 3);

        fonts.Dispose();
        Check.Equal("Schrift: am Ende alles frei", Loaded.Count, 0);
    }

    private static void Slider()
    {
        var size = 22;
        var (fonts, wait) = Create(() => [0, size]);
        var most = 0;
        for (size = 22; size >= 10; size--)
        {
            for (var frame = 0; frame < 48; frame++)
            {
                Frame(fonts, size);
                wait(16);
            }

            most = Math.Max(most, Loaded.Count);
        }

        Check.True("Schrift: beim Probieren sammelt sich nichts an", most <= 3);

        // 13 Größen ausprobiert, die größte kommt dazu.
        size = 99;
        Frame(fonts, size);
        Check.Equal("Schrift: höchstens die größte", loads, 14);
        size = 49;
        Frame(fonts, size);
        Check.Equal("Schrift: auch knapp darüber", loads, 14);
    }

    private static void Waiting()
    {
        var size = 20;
        var (fonts, wait) = Create(() => [0, size]);
        var first = Frame(fonts, size);
        slow = true;
        wait(16);
        size = 21;
        Check.Equal("Schrift: bis zum Laden die ähnlichste", Frame(fonts, size), first);

        slow = false;
        Loaded[^1].Available = true;
        Check.True("Schrift: danach die gewünschte", Frame(fonts, size) != first);

        var (empty, _) = Create(() => [0]);
        slow = true;
        Check.True("Schrift: noch gar keine geladen", Frame(empty, 0) is null);
    }

    private static void OwnFont()
    {
        var (game, _) = Create(() => [0, 20], () => ChatFont.Dalamud);
        Check.True("Schrift: abgeschaltet bleibt Standard, wie es ist", Frame(game, 0) is null && loads == 0);
        Check.True("Schrift: abgeschaltet lädt nur die gewählte Größe", Frame(game, 20) is not null && loads == 1);

        var (own, _) = Create(() => [0, 20]);
        spec = new SingleFontSpec { FontId = new DalamudAssetFontAndFamilyId(Dalamud.DalamudAsset.NotoSansCjkMedium), SizePx = 17 };
        Check.True("Schrift: eigene aus Dalamud bleibt", Frame(own, 0) is null && loads == 0);

        var (gelasio, _) = Create(() => [0, 20], () => ChatFont.Gelasio);
        spec = new SingleFontSpec { FontId = new DalamudAssetFontAndFamilyId(Dalamud.DalamudAsset.NotoSansCjkMedium), SizePx = 17 };
        Check.True("Schrift: Gelasio gilt auch dann, wenn dort eine eigene gewählt ist", Frame(gelasio, 0) is not null);
    }

    private static void Choosing()
    {
        var font = ChatFont.NotoSans;
        var (fonts, wait) = Create(() => [0, 20], () => font);
        var before = Frame(fonts, 20);
        font = ChatFont.Gelasio;
        wait(16);
        Check.True("Schrift: Umstellen lädt die andere", Frame(fonts, 20) != before && loads == 4);

        font = ChatFont.Dalamud;
        wait(1000);
        Frame(fonts, 20);
        Check.Equal("Schrift: und gibt die alten frei", Loaded.Count, 1);

        foreach (var choice in Enum.GetValues<ChatFont>())
        {
            var easy = false;
            (fonts, wait) = Create(() => [0, 20], () => choice, () => easy);
            var normal = Frame(fonts, 20);
            var loadsBefore = loads;
            easy = true;
            wait(1000);
            Check.True($"Leichter lesen: {choice} lädt neu", Frame(fonts, 20) != normal && loads > loadsBefore);
            Check.True($"Leichter lesen: {choice} auch in der Größe aus Dalamud", Frame(fonts, 0) is not null);
            wait(1000);
            easy = false;
            Frame(fonts, 20);
            Check.Equal($"Leichter lesen: {choice} danach wieder wie zuvor", Loaded.Count, choice == ChatFont.Dalamud ? 1 : 2);
        }

        Check.Equal("Schrift: Vorgabe", new Configuration().ChosenFont(), ChatFont.NotoSans);
        Check.Equal("Schrift: früher abgeschaltet bleibt so", new Configuration { SharpFont = false }.ChosenFont(), ChatFont.Dalamud);
        Check.Equal(
            "Schrift: eigene Wahl geht vor",
            new Configuration { SharpFont = false, Font = ChatFont.Gelasio }.ChosenFont(),
            ChatFont.Gelasio);
        Check.Equal(
            "Schrift: eine entfernte zählt nicht", new Configuration { Font = (ChatFont)2 }.ChosenFont(), ChatFont.NotoSans);
    }

    private static void Files()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "fonts");
        var files = new FontFiles(bundled);
        var paths = Enum.GetValues<ChatFont>()
            .Where(font => files.PathOf(font) is not null)
            .ToDictionary(font => font, font => files.PathOf(font)!);
        foreach (var (font, path) in paths)
        {
            var file = new FontFile(File.ReadAllBytes(path));
            Check.True(
                $"{font}: Kleinbuchstaben und Zeile plausibel",
                file.LowercaseHeight is > 0.4f and < 0.6f && file.LineHeight is > 1f and < 1.9f);
            Check.Equal(
                $"{font}: hat, was Deutsch und Französisch brauchen",
                string.Concat("AZaz09ÄÖÜäöüßàâçéèêëîïôùûœŒ«»„“”‚‘’–—…!?*()".Where(c => !file.Characters.Contains(c))),
                string.Empty);
            Check.True($"{font}: kein Japanisch, das kommt aus Noto Sans", !file.Characters.Contains('あ'));

            // Weitergeben dürfen wir sie nur mit Lizenz.
            var family = Path.GetFileName(path).Split('-')[0];
            Check.Equal($"{font}: Lizenz liegt bei", Directory.GetFiles(bundled, $"{family}-*.txt").Length, 1);
        }

        Check.True(
            "Schriftdateien: genau die wählbaren liegen bei",
            Directory.GetFiles(bundled, "*.?tf").Order().SequenceEqual(paths.Values.Order()));
        Check.True(
            "Schriftdateien: Noto Sans und Dalamud brauchen keine",
            files.PathOf(ChatFont.NotoSans) is null && files.PathOf(ChatFont.Dalamud) is null);

        // Wie in der Datei: ō fehlt Atkinson, die übrigen haben es.
        FontFile Read(ChatFont font) => new(File.ReadAllBytes(paths[font]));
        Check.Equal(
            "Schriftdateien: Bereiche ohne ein Zeichen zu viel", "97 99 101 101 8221 8221 0",
            string.Join(" ", ChatFonts.ExactRanges("e”cab")));
        Check.Equal("Schriftdateien: keine Zeichen", "0", string.Join(" ", ChatFonts.ExactRanges([])));
        Check.True(
            "Schriftdateien: „ kommt bei OpenDyslexic aus Noto Sans",
            ChatFonts.IsFlawed(ChatFont.OpenDyslexic, '„') && !ChatFonts.IsFlawed(ChatFont.OpenDyslexic, '“')
            && !ChatFonts.IsFlawed(ChatFont.Gelasio, '„'));
        Check.True("Schriftdateien: fehlende Zeichen erkannt", !Read(ChatFont.AtkinsonHyperlegible).Characters.Contains('ō'));
        Check.True("Schriftdateien: vorhandene auch", Read(ChatFont.Gelasio).Characters.Contains('ō'));
        Check.Equal("Schriftdateien: Zeilenhöhe", MathF.Round(Read(ChatFont.FiraSans).LineHeight, 3), 1.2f);
        Check.Equal("Schriftdateien: Kleinbuchstaben", MathF.Round(Read(ChatFont.FiraSans).LowercaseHeight, 3), 0.527f);

        var whole = File.ReadAllBytes(paths[ChatFont.FiraSans]);
        foreach (var broken in new[] { [], "kaputt"u8.ToArray(), new byte[400], whole[..200], whole[..2000] })
        {
            var refused = false;
            try
            {
                _ = new FontFile(broken);
            }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException)
            {
                refused = true;
            }

            Check.True($"Schriftdateien: beschädigte mit {broken.Length} Bytes wird abgelehnt", refused);
        }
    }

    private sealed class Pushed(int number) : IDisposable
    {
        public int Number => number;

        public void Dispose()
        {
        }
    }

    public class Handle : DispatchProxy
    {
        public int Number { get; set; }

        public bool Available { get; set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_Available": return Available;
                case "Push": return new Pushed(Number);
                case "Dispose": Loaded.Remove(this); return null;
                default: throw new NotSupportedException(method.Name);
            }
        }
    }

    public class Atlas : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "SuppressAutoRebuild": return new Pushed(0);
                case "NewDelegateFontHandle":
                    var created = DispatchProxy.Create<IFontHandle, Handle>();
                    var handle = (Handle)(object)created;
                    handle.Number = ++loads;
                    handle.Available = !slow;
                    Loaded.Add(handle);
                    return created;
                default: throw new NotSupportedException(method.Name);
            }
        }
    }

    public class Builder : DispatchProxy
    {
        private readonly IFontAtlas atlas = DispatchProxy.Create<IFontAtlas, Atlas>();

        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
        {
            "get_FontAtlas" => atlas,
            "get_DefaultFontSpec" => spec,
            "get_FontDefaultSizePx" => 16f,
            _ => throw new NotSupportedException(method.Name),
        };
    }
}
