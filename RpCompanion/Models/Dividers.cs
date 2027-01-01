using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>Trennlinien im Gruppenverlauf, etwa bei einer neuen Gruppe oder einem neuen Inhalt.</summary>
public static class Dividers
{
    /// <summary>Was so kurz nacheinander kommt, steht gemeinsam in einer Linie.</summary>
    public static readonly TimeSpan JoinWindow = TimeSpan.FromSeconds(15);

    private const string Separator = " · ";

    public static ChatEntry Create(long id, DateTime time, string text) =>
        new(id, time, XivChatType.Party, string.Empty, null, text) { IsDivider = true };

    /// <summary>
    /// Hängt die Trennlinie an. Steht direkt davor (im Gruppenverlauf) schon eine, wird sie
    /// mit ihr eins, wenn sie kurz davor kam; dieselbe Linie zweimal hintereinander entfällt.
    /// </summary>
    /// <returns>Falsch, wenn sie entfallen ist.</returns>
    public static bool Add(List<ChatEntry> entries, ChatEntry divider)
    {
        for (var i = entries.Count - 1; i >= 0; i--)
        {
            var last = entries[i];
            if (ChatChannels.KindOf(last.Type) != ChatChannelKind.Party)
                continue;

            if (!last.IsDivider)
                break;

            if (last.Text.Split(Separator).Contains(divider.Text))
                return false;

            if (divider.Time - last.LastTime <= JoinWindow)
            {
                entries[i] = last with
                {
                    Text = last.Text + Separator + divider.Text,
                    LastId = divider.LastId,
                    LastTime = divider.Time,
                };
                return true;
            }

            break;
        }

        entries.Add(divider);
        return true;
    }

    /// <summary>Namen aus den Spieldaten beginnen teils klein ("the Navel").</summary>
    public static string Capitalize(string name) =>
        name.Length > 0 && char.IsLower(name[0]) ? char.ToUpperInvariant(name[0]) + name[1..] : name;
}
