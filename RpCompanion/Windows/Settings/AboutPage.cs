using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using RpCompanion.Localization;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>Version, Unterstützung und Befehle.</summary>
public sealed class AboutPage(ITextureProvider textures, string imageDirectory, SettingsFonts fonts)
{
    private const string KoFiUrl = "https://ko-fi.com/colvar";

    public void Draw(SettingsUi ui)
    {
        using (ui.BeginCard(FontAwesomeIcon.FeatherAlt, L.GroupPlugin))
        {
            if (ui.Shows())
                DrawEmblem(ui);
        }

        using (ui.BeginCard(FontAwesomeIcon.Terminal, L.CommandsHeading))
        {
            ui.Keys(L.CommandChat, null, "/rpchat");
            ui.Keys(L.CommandSettings, null, "/rpconfig");
            ui.Keys(L.CommandSnoop, null, "/rpsnoop");
            ui.Keys(L.CommandProfile, null, "/rpprofile");
        }
    }

    private void DrawEmblem(SettingsUi ui)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = 96 * scale;
        var min = ui.Canvas(side + 6 * scale);
        var after = ImGui.GetCursorScreenPos();
        var time = ui.Motion.Reduced ? 0 : (float)ImGui.GetTime();
        var hover = MathF.Sin(time * 1.6f) * 3 * scale;
        var draw = ImGui.GetWindowDrawList();

        if (textures.GetFromFile(Path.Combine(imageDirectory, "banner_glow.png")).GetWrapOrDefault() is { } glow)
        {
            var center = min + new Vector2(side / 2);
            var radius = new Vector2(side * (0.95f + 0.06f * MathF.Sin(time * 1.3f)));
            draw.AddImage(
                glow.Handle, center - radius, center + radius, Vector2.Zero, Vector2.One, SettingsUi.Color(Vector4.One, 0.55f));
        }

        if (textures.GetFromFile(Path.Combine(imageDirectory, "emblem.png")).GetWrapOrDefault() is { } emblem)
        {
            var from = min + new Vector2(0, 3 * scale + hover);
            draw.AddImage(
                emblem.Handle, from, from + new Vector2(side), Vector2.Zero, Vector2.One, SettingsUi.Color(Vector4.One));
        }

        var left = min.X + side + 22 * scale;
        using (fonts.PushTitle())
            SettingsUi.Text(new Vector2(left, min.Y + 6 * scale), Vector4.One, "RP Companion");

        var version = $"{typeof(Plugin).Assembly.GetName().Version}";
        SettingsUi.Text(new Vector2(left, min.Y + 38 * scale), Theme.Muted, version);

        ImGui.SetCursorScreenPos(new Vector2(left, min.Y + 64 * scale));
        if (ui.Button(L.SupportOnKoFi, FontAwesomeIcon.Coffee, strong: true))
            Util.OpenLink(KoFiUrl);
        if (ImGui.IsItemHovered())
            Theme.Tooltip(KoFiUrl);

        ImGui.SetCursorScreenPos(after);
    }
}
