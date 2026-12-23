using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Plugin.Services;
using RpCompanion.Localization;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Der Tooltip zu einem verlinkten Gegenstand und die Farben aller Links.</summary>
public sealed class ItemTooltip(ItemInfoService items, ITextureProvider textures)
{
    // Zeichen der Spielschrift für "hohe Qualität".
    private const char HighQuality = (char)0xE03C;

    /// <summary>Farbe des Gegenstandsnamens, wie im Spiel nach Seltenheit.</summary>
    private Vector4 ColorOf(uint itemId, bool isHq) => (items.Get(itemId, isHq)?.Rarity ?? 1) switch
    {
        2 => new Vector4(0.62f, 0.95f, 0.65f, 1f),
        3 => new Vector4(0.45f, 0.68f, 1.00f, 1f),
        4 => new Vector4(0.75f, 0.58f, 1.00f, 1f),
        7 => new Vector4(1.00f, 0.62f, 0.78f, 1f),
        _ => new Vector4(0.98f, 0.93f, 0.78f, 1f),
    };

    /// <summary>Farbe eines Links im Text; null, wenn er die Farbe seiner Zeile behält, wie Namen.</summary>
    public Vector4? ColorOf(ChatLink link) => link switch
    {
        ItemLink item => ColorOf(item.ItemId, item.IsHq),
        UrlLink => new Vector4(0.55f, 0.75f, 1f, 1f),
        MapLink or PartyLink => Theme.Gold,
        _ => null,
    };

    public void Draw(uint itemId, bool isHq)
    {
        if (items.Get(itemId, isHq) is not { } info)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        using var spacing = Theme.PushMenuSpacing();
        using var tooltip = ImRaii.Tooltip();

        var icon = textures.GetFromGameIcon(new GameIconLookup(info.IconId, info.IsHq)).GetWrapOrEmpty();
        ImGui.Image(icon.Handle, new Vector2(40, 40) * scale);
        ImGui.SameLine();

        using (ImRaii.Group())
        {
            ImGui.TextColored(ColorOf(itemId, isHq), info.IsHq ? $"{info.Name} {HighQuality}" : info.Name);
            ImGui.TextColored(Theme.Muted, info.Category);
        }

        if (info.ItemLevel > 0)
            ImGui.TextUnformatted(L.ItemLevel(info.ItemLevel));

        if (info.EquipLevel > 0)
            ImGui.TextUnformatted($"{info.Jobs}  ·  {L.RequiredLevel(info.EquipLevel)}");

        if (info.Values.Count > 0)
        {
            ImGui.Separator();
            foreach (var value in info.Values)
                ImGui.TextUnformatted($"{value.Name}  {value.Value}");
        }

        if (info.Bonuses.Count > 0)
        {
            ImGui.Separator();
            foreach (var bonus in info.Bonuses)
                ImGui.TextUnformatted($"{bonus.Name}  {bonus.Value:+0;-0}");
        }

        if (info.Description.Length > 0)
        {
            ImGui.Separator();
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 280 * scale);
            ImGui.TextUnformatted(info.Description);
            ImGui.PopTextWrapPos();
        }
    }
}
