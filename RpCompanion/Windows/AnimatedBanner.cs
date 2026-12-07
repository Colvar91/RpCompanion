using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;

namespace RpCompanion.Windows;

/// <summary>
/// Der bewegte Banner: funkelnde Sterne, Sternschnuppen, ein pulsierender Schein,
/// aufsteigende Funken und ein schwebendes Symbol. Bilder liefern die ruhigen
/// Ebenen, alles Bewegte wird je Frame aus der Zeit berechnet.
/// </summary>
public sealed class AnimatedBanner(ITextureProvider textures, string imageDirectory)
{
    // Koordinatensystem der Ebenen, siehe tools/make_images.py.
    public const float Width = 900;
    public const float Height = 180;

    private const float MeteorPeriod = 6.5f;
    private const float MeteorDuration = 0.9f;

    private static readonly Vector4 StarColor = new(1f, 0.96f, 0.87f, 1f);
    private static readonly Vector4 EmberColor = new(1f, 0.62f, 0.28f, 1f);

    private static readonly (float X, float Y, float Size)[] Sparkles =
        [(630, 40, 12), (792, 68, 8), (513, 25, 6), (855, 22, 5)];

    /// <param name="width">Breite auf dem Bildschirm; die Höhe folgt dem Seitenverhältnis.</param>
    public void Draw(float width, bool animate)
    {
        var origin = ImGui.GetCursorScreenPos();
        var scale = width / Width;
        var size = new Vector2(width, Height * scale);

        // Den Platz immer belegen, damit beim Laden der Bilder nichts springt.
        ImGui.Dummy(size);

        var sky = Load("banner_sky.png");
        var glow = Load("banner_glow.png");
        var front = Load($"banner_front_{L.Code}.png");
        var emblem = Load("emblem.png");
        if (sky is null || glow is null || front is null || emblem is null)
            return;

        var time = animate ? (float)ImGui.GetTime() : 0f;
        var draw = ImGui.GetWindowDrawList();
        Vector2 At(float x, float y) => origin + new Vector2(x, y) * scale;

        draw.PushClipRect(origin, origin + size, true);

        // Oben rund wie das Fenster, damit der Banner dessen Kopf bildet.
        draw.AddImageRounded(
            sky.Handle, origin, origin + size, Vector2.Zero, Vector2.One, Color(Vector4.One, 1f),
            Theme.WindowRounding * ImGuiHelpers.GlobalScale, ImDrawFlags.RoundCornersTop);
        DrawStars(time);

        if (animate)
            DrawMeteor(time);

        var pulse = 0.5f + 0.5f * MathF.Sin(time * 1.3f);
        var radius = 150 + 14 * pulse;
        Image(glow, At(97 - radius, 90 - radius), At(97 + radius, 90 + radius), 0.55f + 0.45f * pulse);

        Image(front, origin, origin + size, 1f);

        // Weicher Übergang in den Fensterhintergrund statt einer harten Kante.
        var solid = Color(Theme.WindowBackground, 1f);
        var clear = Color(Theme.WindowBackground, 0f);
        draw.AddRectFilledMultiColor(At(0, Height - 55), At(Width, Height), clear, clear, solid, solid);

        if (animate)
            DrawEmbers(time);

        var hover = animate ? MathF.Sin(time * 1.6f) * 4f : 0f;
        Image(emblem, At(22, 12 + hover), At(172, 162 + hover), 1f);

        draw.PopClipRect();

        void Image(IDalamudTextureWrap texture, Vector2 min, Vector2 max, float alpha) =>
            draw.AddImage(texture.Handle, min, max, Vector2.Zero, Vector2.One, Color(Vector4.One, alpha));

        void DrawStars(float t)
        {
            for (var i = 0; i < 90; i++)
            {
                // Jeder Stern funkelt in eigenem Takt und zieht langsam nach links.
                var drift = t * (1.5f + 3f * Noise(i, 4));
                var x = Wrap(Noise(i, 1) * Width - drift, Width);
                var y = Noise(i, 2) * Height * 0.82f;
                var twinkle = 0.5f + 0.5f * MathF.Sin(t * (1f + 2.5f * Noise(i, 3)) + Noise(i, 5) * 6.28f);

                draw.AddCircleFilled(
                    At(x, y), (0.6f + 1.3f * Noise(i, 6)) * scale, Color(StarColor, 0.15f + 0.65f * twinkle));
            }

            for (var i = 0; i < Sparkles.Length; i++)
            {
                var (x, y, radiusBase) = Sparkles[i];
                var beat = 0.5f + 0.5f * MathF.Sin(t * 2.1f + i * 1.7f);
                Sparkle(At(x, y), radiusBase * (0.65f + 0.5f * beat) * scale, Color(Theme.Gold, 0.5f + 0.5f * beat));
            }
        }

        // Vierzackiger Stern aus zwei schmalen Rauten.
        void Sparkle(Vector2 center, float r, uint color)
        {
            var thin = r * 0.2f;
            draw.AddQuadFilled(
                center - new Vector2(0, r), center + new Vector2(thin, 0),
                center + new Vector2(0, r), center - new Vector2(thin, 0), color);
            draw.AddQuadFilled(
                center - new Vector2(r, 0), center - new Vector2(0, thin),
                center + new Vector2(r, 0), center + new Vector2(0, thin), color);
        }

        void DrawMeteor(float t)
        {
            var cycle = (int)(t / MeteorPeriod);
            var progress = (t - cycle * MeteorPeriod) / MeteorDuration;
            if (progress is < 0 or > 1)
                return;

            // Startpunkt je Durchlauf ein anderer.
            var start = new Vector2(450 + 420 * Noise(cycle, 7), 5 + 35 * Noise(cycle, 8));
            var path = new Vector2(-230, 90);
            var head = start + path * progress;
            var fade = MathF.Sin(progress * MathF.PI);

            const int pieces = 8;
            for (var i = 0; i < pieces; i++)
            {
                var from = head - path * (0.025f * i);
                var to = head - path * (0.025f * (i + 1));
                var strength = 1f - (float)i / pieces;
                draw.AddLine(At(from.X, from.Y), At(to.X, to.Y), Color(StarColor, fade * strength), 2.2f * strength * scale);
            }
        }

        void DrawEmbers(float t)
        {
            for (var i = 0; i < 16; i++)
            {
                // 0 = gerade aufgestiegen, 1 = verglüht.
                var life = Wrap(t * (0.12f + 0.14f * Noise(i, 9)) + Noise(i, 10), 1f);
                var x = 35 + 130 * Noise(i, 11) + MathF.Sin(t * 1.8f + i) * 5f;
                var y = 170 - life * 140;

                draw.AddCircleFilled(
                    At(x, y), (1f + 1.4f * (1f - life)) * scale, Color(EmberColor, MathF.Sin(life * MathF.PI) * 0.75f));
            }
        }
    }

    private IDalamudTextureWrap? Load(string file) =>
        textures.GetFromFile(Path.Combine(imageDirectory, file)).GetWrapOrDefault();

    private static uint Color(Vector4 color, float alpha) => ImGui.GetColorU32(color with { W = alpha });

    private static float Wrap(float value, float length) => (value % length + length) % length;

    /// <summary>Fester Pseudozufall 0 bis 1, damit nichts zwischen den Frames springt.</summary>
    private static float Noise(int index, int channel)
    {
        var value = MathF.Sin(index * 12.9898f + channel * 78.233f) * 43758.547f;
        return value - MathF.Floor(value);
    }
}
