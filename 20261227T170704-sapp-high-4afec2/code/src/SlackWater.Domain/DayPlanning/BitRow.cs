using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>A row of bits that is read 64 at a time from any position.</summary>
internal sealed class BitRow(int length)
{
    public const int WordBits = 64;

    // One word more than needed, so that a window that starts near the end needs no check.
    private readonly ulong[] words = new ulong[(length / WordBits) + 2];

    public void Clear() => Array.Clear(words);

    public void Set(int position) => words[position / WordBits] |= 1UL << (position % WordBits);

    /// <summary>Sets the bits from first to last, both included, as far as they are in the row.</summary>
    public void SetRange(int first, int last)
    {
        first = first < 0 ? 0 : first;
        last = last < length ? last : length - 1;
        if (first > last)
        {
            return;
        }

        var word = first / WordBits;
        var lastWord = last / WordBits;
        var mask = ulong.MaxValue << (first % WordBits);
        while (word < lastWord)
        {
            words[word++] |= mask;
            mask = ulong.MaxValue;
        }

        words[word] |= mask & (ulong.MaxValue >> (WordBits - 1 - (last % WordBits)));
    }

    /// <summary>The 64 bits that start at a position in the row.</summary>
    public ulong Window(int start)
    {
        var word = start / WordBits;
        var shift = start % WordBits;
        return shift == 0 ? words[word] : (words[word] >> shift) | (words[word + 1] << (WordBits - shift));
    }

    /// <summary>The first set bit at or after a position, or -1.</summary>
    public int FirstFrom(int position)
    {
        var mask = ulong.MaxValue << (position % WordBits);
        for (var word = position / WordBits; word < words.Length; word++)
        {
            var left = words[word] & mask;
            if (left != 0)
            {
                return (word * WordBits) + BitOperations.TrailingZeroCount(left);
            }

            mask = ulong.MaxValue;
        }

        return -1;
    }
}
