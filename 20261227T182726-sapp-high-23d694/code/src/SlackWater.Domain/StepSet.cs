using System.Numerics;

namespace SlackWater.Domain;

/// <summary>Operations on sets of steps of the <see cref="SlotGrid"/>, kept as bits in a slice of a shared array.</summary>
internal static class StepSet
{
    public const int None = -1;
    public const int Words = (SlotGrid.StepCount + BitsPerWord - 1) / BitsPerWord;

    private const int BitsPerWord = 64;

    public static void Add(ulong[] sets, int offset, int step) => sets[offset + (step / BitsPerWord)] |= 1UL << (step % BitsPerWord);

    public static void AddRange(ulong[] sets, int offset, int first, int last)
    {
        if (first > last)
        {
            return;
        }

        var (firstWord, lastWord) = (first / BitsPerWord, last / BitsPerWord);
        var head = ulong.MaxValue << (first % BitsPerWord);
        var tail = ulong.MaxValue >> (BitsPerWord - 1 - (last % BitsPerWord));
        if (firstWord == lastWord)
        {
            sets[offset + firstWord] |= head & tail;
            return;
        }

        sets[offset + firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            sets[offset + word] = ulong.MaxValue;
        }

        sets[offset + lastWord] |= tail;
    }

    public static void Unite(ulong[] target, int targetOffset, ulong[] source, int sourceOffset)
    {
        for (var word = 0; word < Words; word++)
        {
            target[targetOffset + word] |= source[sourceOffset + word];
        }
    }

    public static bool Contains(ulong[] sets, int offset, int step) =>
        (sets[offset + (step / BitsPerWord)] >> (step % BitsPerWord) & 1) != 0;

    /// <summary>The first step that is allowed and neither in the first blocked set nor in the one at <paramref name="blockedOffset"/>.</summary>
    public static int FirstFree(ulong[] allowed, int allowedOffset, ulong[] blocked, int blockedOffset)
    {
        for (var word = 0; word < Words; word++)
        {
            var free = allowed[allowedOffset + word] & ~(blocked[word] | blocked[blockedOffset + word]);
            if (free != 0)
            {
                return (word * BitsPerWord) + BitOperations.TrailingZeroCount(free);
            }
        }

        return None;
    }

    /// <summary>The first member from <paramref name="from"/> on.</summary>
    public static int Next(ulong[] sets, int offset, int from)
    {
        var mask = ulong.MaxValue << (from % BitsPerWord);
        for (var word = from / BitsPerWord; word < Words; word++)
        {
            var members = sets[offset + word] & mask;
            if (members != 0)
            {
                return (word * BitsPerWord) + BitOperations.TrailingZeroCount(members);
            }

            mask = ulong.MaxValue;
        }

        return None;
    }
}
