using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace RpCompanion.Models;

/// <summary>
/// Das deutsche Wörterbuch der Rechtschreibhilfe. Findet Wörter und zu einem falsch geschriebenen
/// die ähnlichsten. Gebaut mit tools/make_words.py, dort steht auch der Aufbau der Datei.
/// </summary>
public sealed class GermanWords
{
    private const int Root = 1;
    private const int TargetShift = 9;
    private const uint LastFlag = 1 << 8;
    private const uint FinalFlag = 1 << 7;
    private const uint LetterMask = 0x7F;
    private const byte NeverFlag = 0x80;
    private const byte FrequencyMask = 0x1F;

    private readonly char[] letters;
    private readonly char[] lowered;
    private readonly uint[] edges;
    private readonly byte[] ranks;
    private readonly Dictionary<string, string?> wrong;

    // Wie viele Wörter ab diesem Knoten noch kommen; daraus ergibt sich die Nummer eines Wortes.
    private readonly int[] below;

    /// <exception cref="InvalidDataException">Die Datei ist beschädigt.</exception>
    public GermanWords(ReadOnlySpan<byte> data)
    {
        try
        {
            if (!data.StartsWith("RPW1"u8))
                throw new InvalidDataException("Das ist kein Wörterbuch.");

            data = data[4..];
            letters = new char[Next16(ref data)];
            foreach (ref var letter in letters.AsSpan())
                letter = (char)Next16(ref data);

            edges = new uint[Next32(ref data)];
            foreach (ref var edge in edges.AsSpan())
                edge = (uint)Next32(ref data);

            var count = Next32(ref data);
            ranks = data[..count].ToArray();
            wrong = Encoding.UTF8.GetString(data[count..])
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('='))
                .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : null);
            lowered = [.. letters.Select(char.ToLowerInvariant)];
            below = new int[edges.Length];
            if (CountBelow(Root) != ranks.Length)
                throw new InvalidDataException("Das Wörterbuch ist unvollständig.");
        }
        catch (Exception ex) when (ex is ArgumentException or IndexOutOfRangeException or OverflowException)
        {
            throw new InvalidDataException("Das Wörterbuch ist beschädigt.", ex);
        }
    }

    public int Count => ranks.Length;

    public bool Contains(ReadOnlySpan<char> word) => Find(word) >= 0;

    /// <summary>Ein Wort, das immer als falsch gilt: "garnicht", "muste".</summary>
    /// <param name="right">Was gemeint ist, sofern es eindeutig ist.</param>
    public bool IsWrong(string word, out string? right)
    {
        if (wrong.TryGetValue(word, out right))
            return true;

        // Groß am Satzanfang, aber nicht "Wirt", nur weil "wirt" falsch ist.
        if (!char.IsUpper(word[0]) || Contains(word) || !wrong.TryGetValue(char.ToLowerInvariant(word[0]) + word[1..], out right))
            return false;

        right = right is null ? null : char.ToUpperInvariant(right[0]) + right[1..];
        return true;
    }

    /// <summary>
    /// Wie häufig ein Wort ist, 0 für selten bis etwa 22; -1, wenn es nicht im Wörterbuch steht
    /// oder nur geduldet ist, wie Vornamen und Kürzel.
    /// </summary>
    public int Frequency(ReadOnlySpan<char> word) =>
        Find(word) is >= 0 and var index && (ranks[index] & NeverFlag) == 0 ? ranks[index] & FrequencyMask : -1;

    /// <summary>Die Wörter, die ähnlich aussehen oder klingen, mit ihrem Abstand.</summary>
    /// <param name="budget">So weit dürfen sie höchstens entfernt sein, siehe <see cref="SpellingDistance"/>.</param>
    public List<(string Word, float Distance, int Frequency)> Similar(string word, float budget)
    {
        var found = new List<(string, float, int)>();
        if (word.Length > SpellingDistance.LongestWord + budget / SpellingDistance.Cheapest)
            return found;

        Visit(Root, 0, new SpellingDistance(word, budget), new char[SpellingDistance.LongestWord], found);
        return found;
    }

    // Sonst liefen die ersten Suchen viel langsamer, bis .NET sie von selbst optimiert, und das Spiel
    // stockte beim ersten Vorschlag. Dasselbe gilt für das Rechnen in SpellingDistance.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Visit(int node, int index, SpellingDistance distance, char[] prefix, List<(string, float, int)> found)
    {
        var depth = distance.Depth;
        if (depth == SpellingDistance.LongestWord)
            return;

        for (var at = node; ; at++)
        {
            var edge = edges[at];
            var letter = (int)(edge & LetterMask);
            var final = (edge & FinalFlag) != 0;
            var target = (int)(edge >> TargetShift);

            prefix[depth] = letters[letter];
            if (distance.Push(lowered[letter]))
            {
                if (final && distance.Total is var total && total <= distance.Budget && (ranks[index] & NeverFlag) == 0)
                    found.Add((new string(prefix, 0, depth + 1), total, ranks[index] & FrequencyMask));

                if (target != 0)
                    Visit(target, index + (final ? 1 : 0), distance, prefix, found);
            }

            distance.Pop();
            index += (final ? 1 : 0) + (target != 0 ? below[target] : 0);
            if ((edge & LastFlag) != 0)
                return;
        }
    }

    private int Find(ReadOnlySpan<char> word)
    {
        var node = Root;
        var index = 0;
        for (var i = 0; i < word.Length; i++)
        {
            if (node == 0)
                return -1;

            for (; ; node++)
            {
                var edge = edges[node];
                var final = (edge & FinalFlag) != 0;
                var target = (int)(edge >> TargetShift);
                if (letters[edge & LetterMask] == word[i])
                {
                    if (i == word.Length - 1)
                        return final ? index : -1;

                    index += final ? 1 : 0;
                    node = target;
                    break;
                }

                if ((edge & LastFlag) != 0)
                    return -1;

                index += (final ? 1 : 0) + (target != 0 ? below[target] : 0);
            }
        }

        return -1;
    }

    private int CountBelow(int node)
    {
        if (below[node] > 0)
            return below[node];

        var count = 0;
        for (var at = node; ; at++)
        {
            var edge = edges[at];
            if ((edge & FinalFlag) != 0)
                count++;
            if (edge >> TargetShift is not 0 and var target)
                count += CountBelow((int)target);
            if ((edge & LastFlag) != 0)
                return below[node] = count;
        }
    }

    private static int Next16(ref ReadOnlySpan<byte> data)
    {
        var value = BinaryPrimitives.ReadUInt16LittleEndian(data);
        data = data[2..];
        return value;
    }

    private static int Next32(ref ReadOnlySpan<byte> data)
    {
        var value = BinaryPrimitives.ReadInt32LittleEndian(data);
        data = data[4..];
        return value;
    }
}
