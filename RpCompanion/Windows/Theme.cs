using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace RpCompanion.Windows;

/// <summary>Wie ein Fenster aussieht.</summary>
public enum Look
{
    /// <summary>Nachtblau, gerundet und mit Rahmen.</summary>
    Standard,

    /// <summary>Wie <see cref="Standard"/>, aber eckig und mit kleineren Abständen.</summary>
    Compact,

    /// <summary>Wie der Chat des Spiels: dunkel durchscheinend, ohne Rahmen, Text mit dunklem Rand.</summary>
    Game,
}

/// <summary>Das gemeinsame Aussehen aller Plugin-Fenster: Nachtblau mit warmem Orange und Gold.</summary>
public static class Theme
{
    public static readonly Vector4 Accent = new(0.90f, 0.47f, 0.20f, 1f);
    public static readonly Vector4 Gold = new(0.91f, 0.77f, 0.47f, 1f);
    public static readonly Vector4 Muted = new(0.55f, 0.54f, 0.62f, 1f);
    public static readonly Vector4 WindowBackground = new(0.075f, 0.070f, 0.105f, 0.97f);

    public const float WindowRounding = 9f;

    // Spiel-Look: Text der Tabs, ein warmes helles Grau wie dort.
    private static readonly Vector4 GameIdle = new(0.89f, 0.88f, 0.85f, 1f);

    // Der dunkle Rand um jeden Buchstaben; die Ecken etwas schwächer, damit er weich wirkt.
    private static readonly Vector4 Edge = new(0f, 0f, 0f, 0.55f);
    private const float CornerEdge = 0.6f;

    private static readonly (ImGuiCol Slot, Vector4 Color)[] Colors =
    [
        (ImGuiCol.WindowBg, WindowBackground),
        (ImGuiCol.ChildBg, new(0.035f, 0.033f, 0.055f, 0.45f)),
        (ImGuiCol.PopupBg, new(0.095f, 0.088f, 0.135f, 0.98f)),
        (ImGuiCol.Border, new(0.91f, 0.77f, 0.47f, 0.22f)),
        (ImGuiCol.Separator, new(0.91f, 0.77f, 0.47f, 0.25f)),
        (ImGuiCol.TitleBg, new(0.095f, 0.085f, 0.135f, 1f)),
        (ImGuiCol.TitleBgActive, new(0.165f, 0.135f, 0.205f, 1f)),
        (ImGuiCol.FrameBg, new(0.155f, 0.145f, 0.215f, 0.85f)),
        (ImGuiCol.FrameBgHovered, new(0.215f, 0.195f, 0.285f, 0.95f)),
        (ImGuiCol.FrameBgActive, new(0.250f, 0.220f, 0.320f, 1f)),
        (ImGuiCol.Button, new(0.200f, 0.180f, 0.275f, 0.90f)),
        (ImGuiCol.ButtonHovered, new(0.62f, 0.34f, 0.19f, 0.90f)),
        (ImGuiCol.ButtonActive, new(0.80f, 0.42f, 0.19f, 1f)),
        (ImGuiCol.Header, new(0.62f, 0.34f, 0.19f, 0.55f)),
        (ImGuiCol.HeaderHovered, new(0.62f, 0.34f, 0.19f, 0.75f)),
        (ImGuiCol.HeaderActive, new(0.80f, 0.42f, 0.19f, 0.90f)),
        (ImGuiCol.Tab, new(0.135f, 0.125f, 0.190f, 0.85f)),
        (ImGuiCol.TabHovered, new(0.80f, 0.43f, 0.20f, 0.90f)),
        (ImGuiCol.TabActive, new(0.58f, 0.31f, 0.18f, 1f)),
        (ImGuiCol.TabUnfocused, new(0.125f, 0.115f, 0.175f, 0.75f)),
        (ImGuiCol.TabUnfocusedActive, new(0.42f, 0.25f, 0.18f, 1f)),
        (ImGuiCol.CheckMark, new(1.00f, 0.62f, 0.30f, 1f)),
        (ImGuiCol.SliderGrab, new(0.80f, 0.43f, 0.20f, 1f)),
        (ImGuiCol.SliderGrabActive, new(1.00f, 0.58f, 0.28f, 1f)),
        (ImGuiCol.ScrollbarBg, new(0f, 0f, 0f, 0f)),
        (ImGuiCol.ScrollbarGrab, new(0.30f, 0.27f, 0.40f, 0.80f)),
        (ImGuiCol.ScrollbarGrabHovered, new(0.42f, 0.37f, 0.52f, 0.90f)),
        (ImGuiCol.ResizeGrip, new(0.91f, 0.77f, 0.47f, 0.15f)),
        (ImGuiCol.ResizeGripHovered, new(0.91f, 0.77f, 0.47f, 0.55f)),
        // Blau statt Orange: Darauf bleiben auch orange Emotes gut lesbar.
        (ImGuiCol.TextSelectedBg, new(0.40f, 0.44f, 0.90f, 0.45f)),
    ];

    // Neutrales Grau wie die Fenster des Spiels. Den Hintergrund des Chats zeichnet
    // DrawGameBackground, deshalb ist er hier durchsichtig.
    private static readonly (ImGuiCol Slot, Vector4 Color)[] GameColors =
    [
        (ImGuiCol.WindowBg, new(0f, 0f, 0f, 0f)),
        (ImGuiCol.ChildBg, new(0f, 0f, 0f, 0f)),
        (ImGuiCol.PopupBg, new(0.110f, 0.110f, 0.110f, 0.96f)),
        (ImGuiCol.Border, new(0.70f, 0.70f, 0.70f, 0.30f)),
        (ImGuiCol.Separator, new(1f, 1f, 1f, 0.15f)),
        (ImGuiCol.TitleBg, new(0.10f, 0.10f, 0.10f, 1f)),
        (ImGuiCol.TitleBgActive, new(0.16f, 0.16f, 0.16f, 1f)),
        (ImGuiCol.FrameBg, new(0f, 0f, 0f, 0.50f)),
        (ImGuiCol.FrameBgHovered, new(0.06f, 0.06f, 0.06f, 0.60f)),
        (ImGuiCol.FrameBgActive, new(0.04f, 0.04f, 0.04f, 0.70f)),
        (ImGuiCol.Button, new(0.20f, 0.20f, 0.20f, 0.75f)),
        (ImGuiCol.ButtonHovered, new(0.32f, 0.32f, 0.32f, 0.85f)),
        (ImGuiCol.ButtonActive, new(0.42f, 0.42f, 0.42f, 0.95f)),
        (ImGuiCol.Header, new(0.40f, 0.40f, 0.40f, 0.45f)),
        (ImGuiCol.HeaderHovered, new(0.45f, 0.45f, 0.45f, 0.60f)),
        (ImGuiCol.HeaderActive, new(0.52f, 0.52f, 0.52f, 0.75f)),
        (ImGuiCol.Tab, new(0.12f, 0.12f, 0.12f, 0.80f)),
        (ImGuiCol.TabHovered, new(0.32f, 0.32f, 0.32f, 0.90f)),
        (ImGuiCol.TabActive, new(0.26f, 0.26f, 0.26f, 1f)),
        (ImGuiCol.TabUnfocused, new(0.12f, 0.12f, 0.12f, 0.75f)),
        (ImGuiCol.TabUnfocusedActive, new(0.22f, 0.22f, 0.22f, 1f)),
        (ImGuiCol.CheckMark, new(1.00f, 0.99f, 0.91f, 1f)),
        (ImGuiCol.SliderGrab, new(0.60f, 0.60f, 0.60f, 1f)),
        (ImGuiCol.SliderGrabActive, new(0.80f, 0.80f, 0.80f, 1f)),
        (ImGuiCol.ScrollbarBg, new(0f, 0f, 0f, 0f)),
        (ImGuiCol.ScrollbarGrab, new(0.75f, 0.75f, 0.75f, 0.30f)),
        (ImGuiCol.ScrollbarGrabHovered, new(0.85f, 0.85f, 0.85f, 0.50f)),
        (ImGuiCol.ResizeGrip, new(1f, 1f, 1f, 0.08f)),
        (ImGuiCol.ResizeGripHovered, new(1f, 1f, 1f, 0.30f)),
        (ImGuiCol.TextSelectedBg, new(0.35f, 0.55f, 0.90f, 0.45f)),
    ];

    private const int StyleVars = 13;

    /// <summary>Wie das Fenster aussieht, das gerade gezeichnet wird.</summary>
    public static Look Current { get; private set; }

    /// <summary>Das Fenster, das gerade gezeichnet wird, ist eckig und kompakt; der Spiel-Look ist es auch.</summary>
    public static bool Compact => Current != Look.Standard;

    /// <summary>Das Fenster, das gerade gezeichnet wird, sieht aus wie der Chat des Spiels.</summary>
    public static bool GameLook => Current == Look.Game;

    // Abstände für Menüs im Fenster, das gerade gezeichnet wird; setzt Push.
    private static (Vector2 Padding, Vector2 Spacing) menuSpacing;

    /// <summary>
    /// Die Abstände für ein Menü oder einen Tooltip. Sie gehen oft mitten aus einem Verlauf oder
    /// einer Kopfzeile auf und erbten sonst, was gerade dort gilt.
    /// </summary>
    public static IDisposable PushMenuSpacing() => ImRaii
        .PushStyle(ImGuiStyleVar.WindowPadding, menuSpacing.Padding)
        .Push(ImGuiStyleVar.ItemSpacing, menuSpacing.Spacing);

    /// <summary>Text, der gerade nicht im Blick steht, etwa nicht gewählte Tabs.</summary>
    public static Vector4 Idle => GameLook ? GameIdle : Muted;

    /// <summary>Deckender Hintergrund für Fenster über dem Verlauf, etwa die Vorschläge.</summary>
    public static Vector4 SolidBackground =>
        GameLook ? new Vector4(0.09f, 0.09f, 0.09f, 0.98f) : WindowBackground with { W = 0.98f };

    /// <summary>Farbe der Fläche unter einem gewählten Eintrag; die Deckkraft bestimmt der Aufrufer.</summary>
    public static Vector4 Selection => GameLook ? Vector4.One : Accent;

    /// <summary>Rundung selbst gezeichneter Flächen wie Tabs und Symbolknöpfe.</summary>
    public static float SmallRounding => Compact ? 0 : 4 * ImGuiHelpers.GlobalScale;

    public static void Push(Look look = Look.Standard)
    {
        Current = look;
        var scale = ImGuiHelpers.GlobalScale;
        var style = ImGui.GetStyle();

        foreach (var (slot, color) in look == Look.Game ? GameColors : Colors)
            ImGui.PushStyleColor(slot, color);

        if (look == Look.Game)
        {
            // Eckig und ohne Rahmen; nur Eingabe und Menüs sind leicht gerundet wie im Spiel.
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 0f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 4f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 3f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 3f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.TabRounding, 3f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(4f, 5f) * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6f, 3f) * scale);

            // Die Zeilen stehen wie im Spiel dicht untereinander.
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6f, 2f) * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 6f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 0f);

            // Nur der Verlauf steht so dicht, die Menüs des Spiels haben mehr Luft.
            menuSpacing = (new Vector2(8f, 7f) * scale, new Vector2(6f, 6f) * scale);
            return;
        }

        var compact = look == Look.Compact;
        var round = compact ? 0f : scale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, WindowRounding * round);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 7f * round);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f * round);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 7f * round);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 8f * round);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 5f * round);
        ImGui.PushStyleVar(ImGuiStyleVar.TabRounding, 6f * round);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, (compact ? new Vector2(5f, 4f) : new Vector2(9f, 9f)) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, (compact ? new Vector2(6f, 3f) : new Vector2(9f, 5f)) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, (compact ? new Vector2(6f, 3f) : new Vector2(8f, 6f)) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, (compact ? 8f : 10f) * scale);

        // Unverändert, nur damit immer gleich viele Werte zurückzunehmen sind.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, style.WindowBorderSize);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, style.ChildBorderSize);
        menuSpacing = (ImGui.GetStyle().WindowPadding, ImGui.GetStyle().ItemSpacing);
    }

    public static void Pop()
    {
        ImGui.PopStyleVar(StyleVars);
        ImGui.PopStyleColor(Current == Look.Game ? GameColors.Length : Colors.Length);
        Current = Look.Standard;
    }

    /// <summary>
    /// Text an eine Stelle zeichnen; im Spiel-Look mit dunklem Rand wie im Chat des Spiels.
    /// Der Rand liegt eine Bildschirmzeile breit um jeden Buchstaben.
    /// </summary>
    public static void AddText(ImDrawListPtr draw, Vector2 position, uint color, string text)
    {
        if (GameLook)
            AddEdge(draw, position, color, text);

        var start = draw.VtxBuffer.Size;
        draw.AddText(position, color, text);
        PhraseBrackets.Tint(draw, start, text);
    }

    /// <summary>Nur der dunkle Rand des Spiel-Looks, für Text, der danach selbst gezeichnet wird.</summary>
    public static void AddEdge(ImDrawListPtr draw, Vector2 position, uint textColor, string text)
    {
        if (text.Length == 0)
            return;

        // Durchscheinender Text bekommt einen ebenso durchscheinenden Rand.
        var alpha = Edge.W * (textColor >> 24) / 255f;
        var side = ImGui.GetColorU32(Edge with { W = alpha });
        var corner = ImGui.GetColorU32(Edge with { W = alpha * CornerEdge });
        var step = MathF.Max(1f, MathF.Round(ImGuiHelpers.GlobalScale));

        draw.AddText(position + new Vector2(-step, 0), side, text);
        draw.AddText(position + new Vector2(step, 0), side, text);
        draw.AddText(position + new Vector2(0, -step), side, text);
        draw.AddText(position + new Vector2(0, step), side, text);
        draw.AddText(position + new Vector2(-step, -step), corner, text);
        draw.AddText(position + new Vector2(step, -step), corner, text);
        draw.AddText(position + new Vector2(-step, step), corner, text);
        draw.AddText(position + new Vector2(step, step), corner, text);
    }

    /// <summary>Ein Stück Text an der Cursorposition, das nicht umbricht; im Spiel-Look mit Rand.</summary>
    public static void Text(string text, Vector4 color)
    {
        if (!GameLook)
        {
            // TextUnformatted: Spielertext darf nie als Format-String gelesen werden.
            using var pushed = ImRaii.PushColor(ImGuiCol.Text, color);
            ImGui.TextUnformatted(text);
            return;
        }

        var position = ImGui.GetCursorScreenPos();
        ImGui.Dummy(ImGui.CalcTextSize(text));
        AddText(ImGui.GetWindowDrawList(), position, ImGui.GetColorU32(color), text);
    }

    /// <summary>
    /// Der Hintergrund im Spiel-Look: dunkel und durchscheinend, zum Rand hin weich auslaufend
    /// wie das Chatfenster des Spiels. Als Erstes in Draw aufrufen, damit er unter allem liegt.
    /// </summary>
    /// <param name="opacity">Die Deckkraft in der Mitte, 0 bis 1; bei 1 ganz schwarz.</param>
    /// <param name="bottom">Wo er unten endet, gemessen von der Oberkante des Fensters; ohne Angabe am Fensterrand.</param>
    public static void DrawGameBackground(float opacity, float? bottom = null)
    {
        if (opacity <= 0)
            return;

        // Übereinanderliegende Schichten, jede etwas kleiner: Zusammen ergeben sie in der Mitte
        // genau die gewählte Deckkraft, nach außen hin immer weniger. Ganz deckend dürfte keine
        // sein, sonst wäre der Rand hart; 99,5 % in der Mitte sehen schon ganz schwarz aus.
        const int Layers = 6;
        var min = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var max = min + size with { Y = Math.Min(size.Y, bottom ?? size.Y) };
        if (max.Y <= min.Y)
            return;

        var feather = MathF.Min(10f * ImGuiHelpers.GlobalScale, MathF.Min(max.X - min.X, max.Y - min.Y) / 4);
        var layer = 1f - MathF.Pow(1f - Math.Clamp(opacity, 0f, 0.995f), 1f / Layers);
        var color = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, layer));
        var draw = ImGui.GetWindowDrawList();

        for (var i = 0; i < Layers; i++)
        {
            var inset = feather * i / Layers;
            draw.AddRectFilled(min + new Vector2(inset), max - new Vector2(inset), color, feather - inset);
        }
    }

    /// <summary>Umbrechender Text; Spielereingaben werden nie als Format-String gelesen.</summary>
    public static void Wrapped(string text)
    {
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    /// <summary>Eine Erklärung am Mauszeiger, umbrochen statt endlos breit.</summary>
    public static void Tooltip(string text)
    {
        using var tooltip = ImRaii.Tooltip();
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 28);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }
}

/// <summary>Basis aller Fenster: wendet das Design an.</summary>
public abstract class ThemedWindow(string name) : Window(name)
{
    /// <summary>Eckig und kompakt oder wie im Spiel; nur die Chatfenster bieten das an.</summary>
    protected virtual Look Look => Look.Standard;

    // PreDraw/PostDraw, weil Rundungen und Ränder schon beim Öffnen des Fensters gelten müssen.
    public override void PreDraw()
    {
        // Festgestellt wird nur über unsere eigene Option. Ein von Dalamud gemerktes
        // "angeheftet" oder "durchklickbar" ließe sich ohne Titelleiste nicht mehr lösen.
        AllowPinning = false;
        AllowClickthrough = false;
        IsPinned = false;
        IsClickthrough = false;

        ScreenClamp.Apply(WindowName);
        Theme.Push(Look);
    }

    public override void PostDraw() => Theme.Pop();
}
