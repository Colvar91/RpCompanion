using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>Misst, wie weit jemand weg steht, der gerade in der Umgebung etwas sagt.</summary>
public sealed class SpeakerDistance(IObjectTable objects)
{
    /// <summary>
    /// Entfernung in Yalm, im Framework-Thread aufrufen. Unendlich, wenn die Person nicht in der
    /// Nähe geladen ist; null in anderen Kanälen, bei Eigenem und ohne eigenen Charakter.
    /// </summary>
    public float? Of(ChatEntry entry)
    {
        if (!ChatRange.AppliesTo(entry.Type) || entry.IsOwn
            || objects.LocalPlayer is not { } me || ChatRange.Speaker(entry) is not { } speaker)
        {
            return null;
        }

        // Welt 0: unbekannt, dann zählt der Name allein.
        var character = objects.OfType<IPlayerCharacter>().FirstOrDefault(
            character => character.Name.TextValue == speaker.Name
                && (speaker.WorldId == 0 || character.HomeWorld.RowId == speaker.WorldId));

        return character is null ? float.PositiveInfinity : Vector3.Distance(me.Position, character.Position);
    }
}
