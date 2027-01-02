using System.Numerics;

namespace SlackWater.Domain.Planning;

/// <summary>A set of cells, kept as bits so that a search looks at 64 cells at a time.</summary>
internal sealed class CellSet(int length)
{
    private const int WordBits = 64;

    // One word more than needed, so that a shifted read never runs off the end.
    private readonly ulong[] words = new ulong[(length / WordBits) + 2];

    public void Add(int cell) => words[cell / WordBits] |= 1UL << cell;

    /// <summary>
    /// The first cell between the bounds that is in this set, is not in <paramref name="blocked"/>
    /// and whose cell <paramref name="shift"/> later is not in <paramref name="blockedLater"/>; or -1.
    /// </summary>
    public int FirstFree(int first, int last, CellSet blocked, CellSet blockedLater, int shift)
    {
        if (first > last)
        {
            return -1;
        }

        var later = blockedLater.words;
        var shiftWords = shift / WordBits;
        var shiftBits = shift % WordBits;
        var lastWord = last / WordBits;
        var keep = ulong.MaxValue << first;
        for (var index = first / WordBits; index <= lastWord; index++)
        {
            var free = words[index] & ~blocked.words[index] & keep;
            keep = ulong.MaxValue;
            if (free == 0)
            {
                continue;
            }

            var offset = index + shiftWords;
            free &= ~((later[offset] >> shiftBits) | (later[offset + 1] << 1 << (WordBits - 1 - shiftBits)));
            if (free != 0)
            {
                var cell = (index * WordBits) + BitOperations.TrailingZeroCount(free);
                return cell <= last ? cell : -1;
            }
        }

        return -1;
    }

    public void AddRange(int first, int last)
    {
        first = Math.Max(first, 0);
        last = Math.Min(last, length - 1);
        if (first > last)
        {
            return;
        }

        var firstWord = first / WordBits;
        var lastWord = last / WordBits;
        var head = ulong.MaxValue << first;
        var tail = ulong.MaxValue >> (WordBits - 1 - (last % WordBits));
        if (firstWord == lastWord)
        {
            words[firstWord] |= head & tail;
            return;
        }

        words[firstWord] |= head;
        for (var index = firstWord + 1; index < lastWord; index++)
        {
            words[index] = ulong.MaxValue;
        }

        words[lastWord] |= tail;
    }

    public void Clear() => Array.Clear(words);

    public void CopyFrom(CellSet other) => Array.Copy(other.words, words, words.Length);
}
