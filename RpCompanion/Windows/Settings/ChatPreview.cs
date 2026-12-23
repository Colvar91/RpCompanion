using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows.Settings;

/// <summary>
/// Ein kleines Stück Chat, das jede Einstellung zu Stil, Schrift, Farben und Anzeige sofort
/// zeigt. Gezeichnet wird es vom selben Code wie der echte Chat.
/// </summary>
public sealed class ChatPreview(Configuration configuration, ChatFonts fonts, Motion motion)
{
    public const float Height = 124;

    private static readonly Vector4 DuskTop = new(0.17f, 0.15f, 0.31f, 1f);
    private static readonly Vector4 DuskBottom = new(0.66f, 0.36f, 0.27f, 1f);

    private const string Me = "Aria Sturm";

    private readonly NameMask mask = new(() => L.PseudonymWord) { OwnName = Me };
    private IReadOnlyList<ChatEntry> entries = [];
    private UiLanguage language;
    private (Look, ChatFont) shown;
    private double shownSince = double.MinValue;

    /// <summary>Ein Abendhimmel, damit man die Deckkraft sieht.</summary>
    public static void DrawDusk(
        ImDrawListPtr draw, Vector2 min, Vector2 max, float rounding, float time, ImDrawFlags corners = ImDrawFlags.None)
    {
        var scale = ImGuiHelpers.GlobalScale;
        SettingsUi.Gradient(draw, min, max, rounding, DuskTop, DuskBottom, corners: corners);

        var size = max - min;
        for (var i = 0; i < 14; i++)
        {
            // Der goldene Schnitt verteilt sie gleichmäßig, ohne dass ein Muster auffällt.
            var x = (0.17f + i * 0.618f) % 1f;
            var y = 0.10f + 0.42f * ((0.41f + i * 0.755f) % 1f);
            var twinkle = 0.5f + 0.5f * MathF.Sin(time * (0.8f + 0.13f * i) + i * 2.1f);
            draw.AddCircleFilled(
                min + size * new Vector2(0.03f + 0.94f * x, y), (0.6f + 0.5f * (i % 3)) * scale,
                SettingsUi.Color(Vector4.One, 0.2f + 0.5f * twinkle));
        }
    }

    public void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var look = configuration.ChatLook();
        var now = ImGui.GetTime();
        if (shown != (look, configuration.ChosenFont()))
        {
            shown = (look, configuration.ChosenFont());
            shownSince = now;
        }

        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.GetContentRegionAvail().X, Height * scale);
        var draw = ImGui.GetWindowDrawList();
        DrawDusk(draw, min, min + size, 10 * scale, motion.Reduced ? 0 : (float)now);
        draw.AddRect(
            min, min + size, SettingsUi.Color(Theme.Gold, 0.28f), 10 * scale, ImDrawFlags.None, scale);

        var inset = new Vector2(14, 12) * scale;
        ImGui.SetCursorScreenPos(min + inset);
        Theme.Push(look);
        try
        {
            DrawChat(look, size - 2 * inset, (float)(now - shownSince));
        }
        finally
        {
            Theme.Pop();
        }

        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(size);
    }

    private void DrawChat(Look look, Vector2 size, float age)
    {
        var background = look == Look.Game
            ? Vector4.Zero
            : Theme.WindowBackground with { W = configuration.WindowOpacity };
        using var color = ImRaii.PushColor(ImGuiCol.ChildBg, background);
        using var chat = ImRaii.Child(
            "##preview", size, look != Look.Game,
            ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.AlwaysUseWindowPadding);
        if (!chat.Success)
            return;

        if (look == Look.Game)
            Theme.DrawGameBackground(configuration.GameBackgroundOpacity());

        if (entries.Count == 0 || language != L.Current)
        {
            language = L.Current;
            entries = Sample();
            mask.Clear();
        }

        mask.Enabled = configuration.HideNames;
        mask.Learn(entries);

        // Die Größe des ersten Tabs ist ohnehin schon geladen.
        using var font = fonts.Push(configuration.Tabs.Count > 0 ? configuration.Tabs[0].FontSize : 0);
        for (var i = 0; i < entries.Count; i++)
        {
            var entrance = motion.Entrance(age - 0.08f * i, 0.35f);
            using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * MathF.Max(entrance, 0.01f));
            ImGui.PushTextWrapPos(0f);
            ChatMessageRenderer.Draw(
                entries[i], configuration.ShowTimestamps, configuration.ShowWorldNames, _ => null, mask);
            ImGui.PopTextWrapPos();
        }
    }

    /// <summary>Eine kurze Szene, in der alles einmal vorkommt.</summary>
    private static List<ChatEntry> Sample()
    {
        var time = new DateTime(2026, 1, 1, 20, 15, 0);
        ChatEntry Line(long id, XivChatType type, string name, string text) =>
            new(id, time.AddMinutes(id), type, name, "Phoenix", text) { SenderWorldId = 1 };

        return
        [
            Line(1, XivChatType.CustomEmote, Me, L.SampleAction + L.SampleSpeech),
            Line(2, XivChatType.Say, "Kira Falkenau", L.SampleFarewell + L.SampleWave),
            Line(3, XivChatType.Party, Me, L.SampleParty),
            Line(4, XivChatType.TellIncoming, "Kira Falkenau", L.SampleTell),
        ];
    }
}
