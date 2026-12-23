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
        Narrow();
    }

    private static (ChatFonts Fonts, Action<long> Wait) Create(Func<IEnumerable<int>> sizes, Func<ChatFont>? font = null)
    {
        Loaded.Clear();
        loads = 0;
        slow = false;
        spec = new SingleFontSpec { FontId = new GameFontAndFamilyId(GameFontFamily.Axis), SizePx = 16 };
        long now = 1000;
        var builder = DispatchProxy.Create<IUiBuilder, Builder>();
        return (new ChatFonts(builder, null!, null!, null!, font ?? (() => ChatFont.NotoSans), sizes) { Clock = () => now }, ms => now += ms);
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

        var (narrow, _) = Create(() => [0, 20], () => ChatFont.ArialNarrow);
        spec = new SingleFontSpec { FontId = new DalamudAssetFontAndFamilyId(Dalamud.DalamudAsset.NotoSansCjkMedium), SizePx = 17 };
        Check.True("Schrift: Arial Narrow gilt auch dann, wenn dort eine eigene gewählt ist", Frame(narrow, 0) is not null);
    }

    private static void Choosing()
    {
        var font = ChatFont.NotoSans;
        var (fonts, wait) = Create(() => [0, 20], () => font);
        var before = Frame(fonts, 20);
        font = ChatFont.ArialNarrow;
        wait(16);
        Check.True("Schrift: Umstellen lädt die andere", Frame(fonts, 20) != before && loads == 4);

        font = ChatFont.Dalamud;
        wait(1000);
        Frame(fonts, 20);
        Check.Equal("Schrift: und gibt die alten frei", Loaded.Count, 1);

        Check.Equal("Schrift: Vorgabe", new Configuration().ChosenFont(), ChatFont.NotoSans);
        Check.Equal("Schrift: früher abgeschaltet bleibt so", new Configuration { SharpFont = false }.ChosenFont(), ChatFont.Dalamud);
        Check.Equal(
            "Schrift: eigene Wahl geht vor",
            new Configuration { SharpFont = false, Font = ChatFont.ArialNarrow }.ChosenFont(),
            ChatFont.ArialNarrow);
    }

    private static void Narrow()
    {
        var substitute = Path.Combine(AppContext.BaseDirectory, "fonts", "texgyreheroscn-regular.otf");
        Check.True("Arial Narrow: Ersatz liegt bei", File.Exists(substitute));
        Check.True("Arial Narrow: Ersatz mit Lizenz", File.Exists(Path.Combine(Path.GetDirectoryName(substitute)!, "GUST-FONT-LICENSE.txt")));
        Check.Equal("Arial Narrow: Zeilenhöhe des Ersatzes", MathF.Round(NarrowFont.LineHeight(File.ReadAllBytes(substitute)), 3), 1.371f);

        var folder = Directory.CreateTempSubdirectory("rpc-fonts");
        try
        {
            string Found(params string[] folders) =>
                string.Join(",", new NarrowFont("ersatz", folders).Candidates().Select(path => Path.GetFileName(path)));

            Check.Equal("Arial Narrow: fehlt sie, kommt der Ersatz", Found(string.Empty, folder.FullName), "ersatz");
            File.WriteAllText(Path.Combine(folder.FullName, "ARIALN.TTF"), "kaputt");
            Check.Equal("Arial Narrow: installiert geht vor, Ersatz bleibt in Reserve", Found(folder.FullName), "ARIALN.TTF,ersatz");
        }
        finally
        {
            folder.Delete(true);
        }

        foreach (var broken in new[] { [], "kaputt"u8.ToArray(), new byte[400], File.ReadAllBytes(substitute)[..200] })
        {
            var refused = false;
            try
            {
                NarrowFont.LineHeight(broken);
            }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException)
            {
                refused = true;
            }

            Check.True($"Arial Narrow: beschädigte Datei mit {broken.Length} Bytes wird abgelehnt", refused);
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
