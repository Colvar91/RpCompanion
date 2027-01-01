using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Windows.Settings;

namespace RpCompanion.Windows;

/// <summary>
/// Basis der Fenster mit dem Banner als Kopf, also der Einstellungen und der Ersteinrichtung.
/// Ihre Größe ist fest, und statt einer Titelleiste dient der Banner zum Verschieben.
/// </summary>
public abstract class BannerWindow : ThemedWindow
{
    private readonly Vector2 fixedSize;
    private readonly float bannerHeight;
    private readonly AnimatedBanner banner;
    private double openSince;

    /// <param name="size">Die feste Größe bei Skalierung 1.</param>
    protected BannerWindow(string name, Vector2 size, float bannerHeight, AnimatedBanner banner, Motion motion)
        : base(name)
    {
        fixedSize = size;
        this.bannerHeight = bannerHeight;
        this.banner = banner;
        Motion = motion;

        // Immer dieselbe Größe, auch wenn jemand früher eine andere gezogen hat.
        Size = size;
        SizeCondition = ImGuiCond.Always;
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    }

    protected Motion Motion { get; }

    public override void OnOpen() => openSince = ImGui.GetTime();

    /// <summary>Die feste Größe, auf einem kleinen Bildschirm so viel davon, wie hineinpasst.</summary>
    /// <param name="screen">Der Bildschirm in Pixeln.</param>
    public static Vector2 SizeFor(Vector2 size, Vector2 screen, float scale) => Vector2.Min(size, screen / scale);

    public override void PreDraw()
    {
        base.PreDraw();
        Size = SizeFor(fixedSize, ImGui.GetMainViewport().Size, ImGuiHelpers.GlobalScale);

        // Kein Innenabstand, damit der Banner bis an den Rand reicht.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);

        // Beim Öffnen blendet es kurz ein.
        var entrance = Motion.Entrance((float)(ImGui.GetTime() - openSince), 0.22f);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * (0.05f + 0.95f * entrance));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(2);
        base.PostDraw();
    }

    public override void Draw()
    {
        var margin = Margin;

        // Die Bereiche unter dem Banner bekommen wieder ihren normalen Innenabstand.
        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(margin));

        var width = ImGui.GetWindowWidth();
        var top = bannerHeight * ImGuiHelpers.GlobalScale;
        banner.Draw(new Vector2(width, top), Motion.Reduced);
        DrawCloseButton(width);

        ImGui.SetCursorPos(new Vector2(margin, top));
        DrawContent(margin, ImGui.GetWindowHeight() - top - margin);
    }

    /// <summary>So weit bleibt der Inhalt vom Rand weg.</summary>
    protected virtual float Margin => 10 * ImGuiHelpers.GlobalScale;

    /// <summary>Alles unter dem Banner.</summary>
    /// <param name="height">Der Platz bis zum unteren Rand.</param>
    protected abstract void DrawContent(float margin, float height);

    /// <summary>Das Kreuz auf dem Banner wurde angeklickt.</summary>
    protected virtual void Close() => IsOpen = false;

    /// <summary>Runder Schließen-Knopf oben rechts auf dem Banner.</summary>
    private void DrawCloseButton(float windowWidth)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = 26 * scale;

        ImGui.SetCursorPos(new Vector2(windowWidth - side - 9 * scale, 9 * scale));
        if (ImGui.InvisibleButton("##close", new Vector2(side)))
            Close();

        var hover = Motion.To(ImGui.GetID("##close"), ImGui.IsItemHovered());
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var draw = ImGui.GetWindowDrawList();
        draw.AddCircleFilled(
            center, side / 2 + scale * hover,
            SettingsUi.Color(Vector4.Lerp(new Vector4(0f, 0f, 0f, 0.45f), Theme.Accent, hover)));

        // Das Kreuz dreht sich unter der Maus um ein Viertel.
        var arm = 4.5f * scale;
        var color = SettingsUi.Color(Vector4.Lerp(Theme.Gold, Vector4.One, hover));
        for (var i = 0; i < 2; i++)
        {
            var angle = MathF.PI * (0.25f + 0.5f * i + 0.5f * hover);
            var end = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * arm;
            draw.AddLine(center - end, center + end, color, 2 * scale);
        }
    }
}
