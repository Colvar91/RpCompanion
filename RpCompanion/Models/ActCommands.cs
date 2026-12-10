using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Steuerbefehle für ACT (Advanced Combat Tracker), die als Echo im Chat landen.
/// LMeter etwa beendet nach jedem Kampf die Aufzeichnung mit "/e end"; ACT liest das
/// mit, für Menschen ist es nur Rauschen.
/// </summary>
public static class ActCommands
{
    public static bool IsEncounterEnd(XivChatType type, string text) =>
        type == XivChatType.Echo && text.Trim().Equals("end", StringComparison.OrdinalIgnoreCase);
}
