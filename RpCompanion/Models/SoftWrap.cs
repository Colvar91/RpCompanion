using System.Text;

namespace RpCompanion.Models;

/// <summary>
/// Zeilenumbruch für das große Textfeld, das selbst nicht umbrechen kann: Leerzeichen
/// werden zu Zeilenwechseln und zurück. Länge und Positionen bleiben dabei gleich,
/// der Cursor bleibt also stehen.
/// </summary>
public static class SoftWrap
{
    private const byte Space = (byte)' ';
    private const byte Break = (byte)'\n';

    public static string Apply(string text, float width, Func<string, float> measure)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return Apply(bytes, width, measure) ? Encoding.UTF8.GetString(bytes) : text;
    }

    /// <returns>true, wenn sich etwas geändert hat.</returns>
    public static bool Apply(Span<byte> utf8, float width, Func<string, float> measure)
    {
        var changed = false;
        var spaceWidth = measure(" ");
        var x = 0f;
        var start = 0;

        while (start < utf8.Length)
        {
            var end = start;
            while (end < utf8.Length && utf8[end] is not (Space or Break))
                end++;

            var wordWidth = end > start ? measure(Encoding.UTF8.GetString(utf8[start..end])) : 0f;

            if (start == 0)
            {
                x = wordWidth;
            }
            else
            {
                // Das Trennzeichen davor entscheidet, ob hier eine neue Zeile beginnt.
                var wraps = x + spaceWidth + wordWidth > width;
                Set(utf8, start - 1, wraps ? Break : Space);
                x = wraps ? wordWidth : x + spaceWidth + wordWidth;
            }

            start = end + 1;
        }

        // Ein Zeilenwechsel ganz am Ende (Eingabetaste) zählt als Leerzeichen.
        if (utf8.Length > 0 && utf8[^1] == Break)
            Set(utf8, utf8.Length - 1, Space);

        return changed;

        void Set(Span<byte> bytes, int index, byte value)
        {
            if (bytes[index] == value)
                return;

            bytes[index] = value;
            changed = true;
        }
    }

    /// <summary>Überträgt die Umbrüche in den Text, wie ihn das Feld selbst hält.</summary>
    /// <param name="field">Ein Wert je Zeichen, anders als in UTF-8.</param>
    public static void CopyBreaks(ReadOnlySpan<byte> utf8, Span<ushort> field)
    {
        var index = 0;
        foreach (var value in utf8)
        {
            // Folgebytes gehören zum Zeichen davor.
            if ((value & 0xC0) == 0x80)
                continue;

            if (value is Space or Break)
                field[index] = value;

            index++;
        }
    }
}
