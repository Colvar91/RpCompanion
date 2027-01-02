using System.Text;
using Dalamud.Game.Text;

namespace RpCompanion.Models;

/// <summary>
/// Erkennt Fortsetzungen aufgeteilter Nachrichten und setzt sie zu einem Block
/// zusammen. Ohne Markierung im Text gilt als Fortsetzung: gleicher Absender und
/// Kanal, kurz nacheinander, und der vorige Teil war nahezu voll. Ein kürzerer Teil, den
/// <see cref="MessageSplitter"/> an einem Satzende abgeschnitten hat, zählt, wenn der
/// nächste gleich darauf kommt, und einer von beliebiger Länge, wenn danach ein so langer
/// Link kommt, dass er nicht mehr hineinpasste. Mit Fortsetzungszeichen wie "…" oder "(1/3)" am Ende, auch
/// von Hand geschriebenen, darf der nächste Teil länger dauern; die Zeichen verschwinden
/// beim Zusammensetzen.
/// </summary>
public static class MessageMerger
{
    /// <summary>Kürzere Nachrichten gelten als abgeschlossen.</summary>
    public const int FullPartChars = 180;

    // Japanisch und Co. brauchen drei Bytes je Zeichen: Dort ist ein Teil schon mit
    // rund 165 Zeichen voll, weil das Spiel nach Bytes begrenzt.
    public const int FullPartBytes = 350;

    public static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(6);

    /// <summary>
    /// So lang muss ein Teil mindestens sein, der am Satzende geteilt wurde. Sein Rest kommt
    /// nach der Pause beim Senden (siehe <see cref="PartPacing"/>) plus etwas Verzögerung; so
    /// schnell schreibt kaum jemand von Hand weiter.
    /// </summary>
    public const int QuickPartChars = 100;

    public const int QuickPartBytes = 200;

    public static readonly TimeSpan QuickPause = TimeSpan.FromSeconds(5);

    /// <summary>
    /// So lange darf der nächste Teil nach einem eindeutigen Fortsetzungszeichen wie "→"
    /// dauern, nach einer Nummer wie "(1/3)" noch länger: Von Hand braucht er seine Zeit.
    /// Kam inzwischen etwas anderes, gilt <see cref="MaxPause"/>, damit nicht weit oben im
    /// Verlauf noch Text dazukommt.
    /// </summary>
    public static readonly TimeSpan MarkedPause = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan NumberedPause = TimeSpan.FromMinutes(2);

    // So weit zurück wird gesucht, falls andere dazwischengeschrieben haben.
    private const int SearchDepth = 30;

    /// <summary>Reiht eine Nachricht in den Verlauf ein: als eigene Zeile oder am Ende ihres Blocks.</summary>
    public static void Append(List<ChatEntry> entries, ChatEntry next)
    {
        var continued = FindContinued(entries, next);

        // Zweimal dasselbe, etwa eine lange Werbung im Rufen, ist keine Fortsetzung.
        if (continued >= 0 && entries[continued].Text != next.Text)
            entries[continued] = Merge(entries[continued], next);
        else
            entries.Add(next);
    }

    /// <summary>Index der Nachricht, die <paramref name="next"/> fortsetzt, sonst -1.</summary>
    public static int FindContinued(IReadOnlyList<ChatEntry> entries, ChatEntry next)
    {
        if (next.Type == XivChatType.StandardEmote || ChatChannels.IsGameMessage(next.Type))
            return -1;

        // Echo hat keinen Absender: Zusammen gehört nur, was man selbst mit /echo geschickt hat,
        // nicht die Zeilen verschiedener Plugins.
        if (next is { Type: XivChatType.Echo, IsOwn: false })
            return -1;

        for (var i = entries.Count - 1; i >= 0 && i >= entries.Count - SearchDepth; i--)
        {
            var candidate = entries[i];

            // Über eine Trennlinie hinweg (neue Gruppe, neuer Inhalt) wird nichts angehängt.
            if (candidate.IsDivider)
                return -1;

            if (candidate.Type != next.Type
                || candidate.SenderName != next.SenderName
                || candidate.SenderWorld != next.SenderWorld
                || candidate.IsOwn != next.IsOwn)
            {
                continue;
            }

            // Nur die neueste Nachricht dieses Absenders kann fortgesetzt werden.
            if (candidate.IsComplete)
                return -1;

            // "(3/3)", zu dem die Teile davor fehlen: Auch danach kommt nichts mehr.
            if (ContinuationMarks.Find(candidate.Text) is { IsLast: true })
                return -1;

            var pause = next.Time - candidate.LastTime;
            if (Announced(candidate, next) is { } trailer)
                return ContinuesMarked(trailer, next, pause, latest: i == entries.Count - 1) ? i : -1;

            return (pause <= MaxPause && LastPartReaches(candidate, FullPartChars, FullPartBytes))
                || (pause <= QuickPause
                    && (LastPartReaches(candidate, QuickPartChars, QuickPartBytes) || HadNoRoomFor(candidate, next)))
                ? i
                : -1;
        }

        return -1;
    }

    /// <summary>Ob <paramref name="next"/> auf einen Teil mit Fortsetzungszeichen folgt.</summary>
    private static bool ContinuesMarked(ContinuationTrailer trailer, ChatEntry next, TimeSpan pause, bool latest)
    {
        // Eine neue Zählung beginnt etwas Neues.
        if (trailer.IsNumbered && ContinuationMarks.Find(next.Text) is { IsNumbered: true } following
            && (following.Index != trailer.Index + 1 || following.Count != trailer.Count))
        {
            return false;
        }

        // "…" endet auch gern einen Satz; danach zählt es nur, wenn es gleich weitergeht.
        var allowed = !latest || trailer.IsAmbiguous ? MaxPause
            : trailer.IsNumbered ? NumberedPause
            : MarkedPause;
        return pause <= allowed;
    }

    /// <summary>Das Fortsetzungszeichen, mit dem der letzte Teil des Blocks endet.</summary>
    private static ContinuationTrailer? Announced(ChatEntry entry, ChatEntry next) =>
        ContinuationMarks.Announcing(entry.Text, entry.LastPartLength, LastPartBytes(entry))
        ?? (HadNoRoomFor(entry, next) && ContinuationMarks.Find(entry.Text) is { IsLast: false } trailer ? trailer : null);

    /// <summary>
    /// Ob <paramref name="next"/> mit einem Link oder Wort beginnt, das hinter den letzten Teil nicht
    /// mehr in eine Nachricht passte. Dann musste dort geteilt werden, auch wenn er noch kurz war.
    /// </summary>
    private static bool HadNoRoomFor(ChatEntry entry, ChatEntry next)
    {
        // Japanisch hat keine Leerzeichen und lässt sich fast überall teilen: kein langes Wort.
        var word = next.Text.AsSpan();
        var end = word.IndexOf(' ');
        if (end >= 0)
            word = word[..end];

        return entry.LastPartLength + 1 + word.Length > MessageSplitter.PartChars
            && !word.ContainsAnyInRange('\u2E80', '\uFFEF');
    }

    private static bool LastPartReaches(ChatEntry entry, int chars, int bytes) =>
        entry.LastPartLength >= chars || LastPartBytes(entry) >= bytes;

    private static int LastPartBytes(ChatEntry entry) =>
        Encoding.UTF8.GetByteCount(entry.Text.AsSpan(entry.Text.Length - entry.LastPartLength));

    public static ChatEntry Merge(ChatEntry block, ChatEntry next)
    {
        // Das Fortsetzungszeichen hat seinen Zweck erfüllt.
        var trailer = Announced(block, next);
        var blockText = trailer is { } announced ? block.Text[..^announced.Length] : block.Text;
        var blockLinks = trailer is null ? block.Links : [.. block.Links.Where(link => link.End <= blockText.Length)];

        // Nach "(3/3)" ist der Block fertig, und die Nummer muss auch nicht stehen bleiben.
        var nextText = next.Text;
        var nextLinks = next.Links;
        var lastPartLength = next.LastPartLength;
        var complete = false;
        if (trailer is { IsNumbered: true } && ContinuationMarks.Find(next.Text) is { IsLast: true } last)
        {
            nextText = nextText[..^last.Length];
            nextLinks = [.. nextLinks.Where(link => link.End <= nextText.Length)];
            lastPartLength = Math.Max(0, lastPartLength - last.Length);
            complete = true;
        }

        // Japanisch wird ohne Leerzeichen geteilt und so auch wieder zusammengesetzt.
        var gap = MessageSplitter.Gap(blockText, nextText);
        return block with
        {
            Text = blockText + gap + nextText,
            IsMention = block.IsMention || next.IsMention,
            MentionId = next.IsMention ? next.MentionId : block.MentionId,
            Distance = ChatRange.Closer(block.Distance, next.Distance),
            Links = [.. blockLinks, .. ChatLinks.Shift(nextLinks, blockText.Length + gap.Length)],
            LastId = next.LastId,
            LastTime = next.LastTime,
            LastPartLength = lastPartLength,
            IsComplete = complete,
        };
    }
}
