using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;

namespace RpCompanion.Windows.Settings;

/// <summary>Alle Versionen auf einem Zeitstrahl, neueste zuerst und aufgeklappt.</summary>
public sealed class ChangesPage
{
    private static readonly Vector4 Green = new(0.55f, 0.85f, 0.55f, 1f);

    private readonly HashSet<string> open = [Changelog.Releases[0].Version];

    public void Draw(SettingsUi ui, float age)
    {
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        var culture = CultureInfo.GetCultureInfo(L.Code);

        for (var i = 0; i < Changelog.Releases.Count; i++)
        {
            // Nur die ersten sind beim Aufschlagen zu sehen, der Rest braucht keinen Auftritt.
            var entrance = ui.Motion.Entrance(age - 0.035f * Math.Min(i, 12), 0.3f);
            using var alpha = ImRaii.PushStyle(
                ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * MathF.Max(entrance, 0.01f));
            DrawRelease(ui, Changelog.Releases[i], culture, i == 0, i == Changelog.Releases.Count - 1);
        }
    }

    private void DrawRelease(SettingsUi ui, Release release, CultureInfo culture, bool newest, bool oldest)
    {
        using var id = ImRaii.PushId(release.Version);
        var scale = ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var height = 34 * scale;
        var draw = ImGui.GetWindowDrawList();

        if (ImGui.InvisibleButton("##release", new Vector2(width, height)) && !open.Remove(release.Version))
            open.Add(release.Version);

        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        var isOpen = open.Contains(release.Version);
        var on = ui.Motion.To(ImGui.GetID("open"), isOpen);
        var hover = ui.Motion.To(ImGui.GetID("hover"), ImGui.IsItemHovered());
        var node = start + new Vector2(12 * scale, height / 2);
        var left = start.X + 32 * scale;
        var textY = start.Y + (height - ImGui.GetTextLineHeight()) / 2;

        draw.AddRectFilled(
            new Vector2(left - 8 * scale, start.Y + 2 * scale), start + new Vector2(width, height - 2 * scale),
            SettingsUi.Color(Vector4.Lerp(Vector4.One, Theme.Accent, on), 0.02f + 0.05f * hover + 0.08f * on), 8 * scale);
        SettingsUi.Text(new Vector2(left, textY), Vector4.Lerp(Vector4.One with { W = 0.85f }, Theme.Gold, on), release.Version);

        var x = left + 78 * scale;
        if (newest)
        {
            var size = ImGui.CalcTextSize(L.CurrentVersion) + new Vector2(14, 4) * scale;
            var badge = new Vector2(x, start.Y + (height - size.Y) / 2);
            SettingsUi.Gradient(
                draw, badge, badge + size, size.Y / 2, new Vector4(1f, 0.60f, 0.30f, 1f), Theme.Accent, horizontal: true);
            SettingsUi.Text(badge + new Vector2(7, 2) * scale, Vector4.One, L.CurrentVersion);
        }

        var date = release.Date.ToString("d", culture);
        SettingsUi.Text(
            new Vector2(start.X + width - 32 * scale - ImGui.CalcTextSize(date).X, textY), Theme.Muted, date);
        SettingsUi.Chevron(
            start + new Vector2(width - 16 * scale, height / 2), MathF.PI * on,
            SettingsUi.Color(Vector4.Lerp(Theme.Muted, Theme.Gold, MathF.Max(on, hover))));

        using (var body = ui.BeginReveal("body", isOpen))
        {
            if (body.Visible)
            {
                foreach (var change in release.Changes)
                    DrawChange(change, left, start.X + width - left - 12 * scale);

                ImGui.Dummy(new Vector2(0, 8 * scale));
            }
        }

        // Der Zeitstrahl verbindet diesen Punkt mit dem nächsten.
        var end = ImGui.GetCursorScreenPos();
        if (!oldest)
        {
            draw.AddLine(
                node + new Vector2(0, 9 * scale), new Vector2(node.X, end.Y + height / 2 - 9 * scale),
                SettingsUi.Color(Theme.Gold, 0.20f), 1.5f * scale);
        }

        SettingsUi.Glow(
            draw, node - new Vector2(3 * scale), node + new Vector2(3 * scale), 3 * scale, Theme.Accent, 0.5f * on);
        draw.AddCircleFilled(
            node, (4 + 1.5f * on + hover) * scale,
            SettingsUi.Color(Vector4.Lerp(new Vector4(0.42f, 0.38f, 0.45f, 1f), Theme.Accent, MathF.Max(on, 0.6f * hover))));
        ImGui.Dummy(Vector2.Zero);
    }

    private static void DrawChange(Change change, float left, float width)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorScreenPos();
        var line = ImGui.GetTextLineHeight();

        // Woran man die Art erkennt, steht im deutschen Text immer gleich davor.
        var (icon, color) = change.De.StartsWith("Behoben", StringComparison.Ordinal) ? (FontAwesomeIcon.Wrench, Green)
            : change.De.StartsWith("Neu", StringComparison.Ordinal) ? (FontAwesomeIcon.Star, Theme.Gold)
            : (FontAwesomeIcon.ArrowUp, Theme.Accent);

        var indent = 22 * scale;
        var top = start.Y + 5 * scale;
        SettingsUi.Icon(new Vector2(left + 7 * scale, top + line / 2), icon, color, 0.8f);
        SettingsUi.Text(
            new Vector2(left + indent, top), new Vector4(0.86f, 0.85f, 0.89f, 1f), change.Text, width - indent);
        var height = ImGui.CalcTextSize(change.Text, false, width - indent).Y;
        ImGui.SetCursorScreenPos(new Vector2(start.X, top + height + 3 * scale));
    }
}
