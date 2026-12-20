using Dalamud.Game;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using RpCompanion.Localization;

namespace RpCompanion.Services;

/// <summary>Eine Zeile mit Bezeichnung und Wert, etwa "Stärke +12".</summary>
public readonly record struct ItemStat(string Name, int Value);

/// <summary>Alles, was der Tooltip eines Gegenstands zeigt.</summary>
public sealed record ItemInfo(
    string Name,
    uint IconId,
    int Rarity,
    bool IsHq,
    string Category,
    int ItemLevel,
    int EquipLevel,
    string Jobs,
    IReadOnlyList<ItemStat> Values,
    IReadOnlyList<ItemStat> Bonuses,
    string Description)
{
    public bool IsEquipment { get; init; }

    /// <summary>Questgegenstand.</summary>
    public bool IsEventItem { get; init; }
}

/// <summary>Liest Gegenstände aus den Spieldaten, in der Sprache der Oberfläche.</summary>
public sealed class ItemInfoService(IDataManager data, IPluginLog log)
{
    // Ab hier beginnen die Nummern der Questgegenstände.
    private const uint FirstEventItem = 2_000_000;

    // Zeilennummern der Werte im Blatt BaseParam.
    private const uint PhysicalDamage = 12;
    private const uint MagicDamage = 13;
    private const uint Defense = 21;
    private const uint MagicDefense = 24;

    // Ein Ausrüstungsstück mit Werten, an dem Preload alle nötigen Blätter öffnet.
    private const uint SampleEquipment = 1601;

    // Wird in jedem Frame abgefragt, solange ein Link zu sehen ist.
    private readonly Dictionary<(uint Id, bool IsHq, UiLanguage Language), ItemInfo?> cache = [];

    private UiLanguage? preloaded;

    /// <summary>
    /// Öffnet die Spieldaten im Hintergrund. Sonst geschähe das beim ersten Gegenstand im Chat
    /// mitten im Zeichnen und das Spiel hakte kurz (gemessen 50 bis 300 ms). Nach einem
    /// Sprachwechsel erneut aufrufen; ohne Wechsel geschieht nichts.
    /// </summary>
    public void Preload()
    {
        if (preloaded == L.Current)
            return;

        preloaded = L.Current;
        _ = Task.Run(() =>
        {
            try
            {
                // Das Ergebnis wird verworfen: Der Zwischenspeicher gehört dem Zeichnen.
                ReadItem(SampleEquipment, isHq: true);
                ReadEventItem(FirstEventItem);
            }
            catch (Exception ex)
            {
                log.Warning(ex, "Gegenstandsdaten konnten nicht vorab geladen werden.");
            }
        });
    }

    /// <returns>null, wenn der Gegenstand nicht gelesen werden kann.</returns>
    public ItemInfo? Get(uint itemId, bool isHq)
    {
        var key = (itemId, isHq, L.Current);
        if (cache.TryGetValue(key, out var info))
            return info;

        try
        {
            info = itemId >= FirstEventItem ? ReadEventItem(itemId) : ReadItem(itemId, isHq);
        }
        catch (Exception ex)
        {
            log.Warning(ex, $"Gegenstand {itemId} konnte nicht gelesen werden.");
        }

        cache[key] = info;
        return info;
    }

    private static ClientLanguage Language => L.Current switch
    {
        UiLanguage.German => ClientLanguage.German,
        UiLanguage.French => ClientLanguage.French,
        UiLanguage.Japanese => ClientLanguage.Japanese,
        _ => ClientLanguage.English,
    };

    private ItemInfo? ReadEventItem(uint itemId)
    {
        if (data.GetExcelSheet<EventItem>(Language).GetRowOrDefault(itemId) is not { } item)
            return null;

        return new ItemInfo(
            item.Name.ExtractText(), item.Icon, 1, false, string.Empty, 0, 0, string.Empty, [], [], string.Empty)
        {
            IsEventItem = true,
        };
    }

    private ItemInfo? ReadItem(uint itemId, bool isHq)
    {
        if (data.GetExcelSheet<Item>(Language).GetRowOrDefault(itemId) is not { } item)
            return null;

        // Was die hohe Qualität zusätzlich gibt, je Wert.
        var extra = new Dictionary<uint, int>();
        if (isHq)
        {
            for (var i = 0; i < item.BaseParamSpecial.Count; i++)
            {
                var id = item.BaseParamSpecial[i].RowId;
                if (id != 0)
                    extra[id] = item.BaseParamValueSpecial[i];
            }
        }

        var parameters = data.GetExcelSheet<BaseParam>(Language);
        var isEquipment = item.EquipSlotCategory.RowId != 0;

        var values = new List<ItemStat>();
        if (isEquipment)
        {
            AddValue(PhysicalDamage, item.DamagePhys);
            AddValue(MagicDamage, item.DamageMag);
            AddValue(Defense, item.DefensePhys);
            AddValue(MagicDefense, item.DefenseMag);
        }

        var bonuses = new List<ItemStat>();
        for (var i = 0; i < item.BaseParam.Count; i++)
        {
            var id = item.BaseParam[i].RowId;
            if (id != 0)
                bonuses.Add(new ItemStat(NameOf(id), item.BaseParamValue[i] + extra.GetValueOrDefault(id)));
        }

        return new ItemInfo(
            item.Name.ExtractText(),
            item.Icon,
            item.Rarity,
            isHq,
            item.ItemUICategory.ValueNullable?.Name.ExtractText() ?? string.Empty,
            isEquipment ? (int)item.LevelItem.RowId : 0,
            isEquipment ? item.LevelEquip : 0,
            isEquipment ? item.ClassJobCategory.ValueNullable?.Name.ExtractText() ?? string.Empty : string.Empty,
            values,
            bonuses,
            item.Description.ExtractText().Trim())
        {
            IsEquipment = isEquipment,
        };

        string NameOf(uint id) => parameters.GetRowOrDefault(id)?.Name.ExtractText() ?? "?";

        void AddValue(uint id, int value)
        {
            if (value > 0)
                values.Add(new ItemStat(NameOf(id), value + extra.GetValueOrDefault(id)));
        }
    }
}
