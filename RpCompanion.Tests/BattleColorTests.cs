using Dalamud.Game.Text;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Der Kampflog bekommt je Art seine Farbe, alles andere bleibt, wie es war.</summary>
public static class BattleColorTests
{
    public static void Run()
    {
        (int Kind, ChatColor Color)[] expected =
        [
            (41, ChatColor.Damage), (42, ChatColor.Miss), (43, ChatColor.BattleAction), (44, ChatColor.BattleItem),
            (45, ChatColor.Healing), (46, ChatColor.Buff), (48, ChatColor.Buff), (47, ChatColor.Debuff), (49, ChatColor.Debuff),
        ];

        foreach (var (kind, color) in expected)
            Check.Equal($"Kampffarbe: Art {kind}", ChatPalette.KeyFor((XivChatType)kind), color);

        // Mit Angaben zu Ursprung und Ziel in den oberen Bits bleibt es dieselbe Art.
        Check.Equal("Kampffarbe: mit Beziehung", ChatPalette.KeyFor((XivChatType)(41 | (2 << 11))), ChatColor.Damage);

        Check.Equal("Kampffarbe: Sagen unverändert", ChatPalette.KeyFor(XivChatType.Say), ChatColor.Speech);
        Check.Equal("Kampffarbe: Systemmeldung unverändert", ChatPalette.KeyFor(XivChatType.SystemMessage), ChatColor.System);
        Check.Equal("Kampffarbe: Kampfsystem", ChatPalette.KeyFor((XivChatType)58), ChatColor.BattleSystem);
        Check.Equal("Kampffarbe: Kampfsystem sieht aus wie bisher",
            ChatPalette.Default(ChatColor.BattleSystem), ChatPalette.Default(ChatColor.System));

        var colors = expected.Select(pair => ChatPalette.Default(pair.Color)).Distinct().Count();
        Check.Equal("Kampffarbe: jede Art unterscheidbar", colors, 7);
    }
}
