using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>A set of arrival steps as bits.</summary>
internal static class SlotSet
{
    public static readonly int Words = (ArrivalSteps.Count + 63) / 64;

    public static void Add(ulong[] set, int step) => set[step >> 6] |= 1UL << step;

    public static void AddRange(ulong[] set, int offset, int first, int last)
    {
        var firstWord = first >> 6;
        var lastWord = last >> 6;
        var head = ulong.MaxValue << first;
        var tail = ulong.MaxValue >> (63 - (last & 63));
        if (firstWord == lastWord)
        {
            set[offset + firstWord] |= head & tail;
            return;
        }

        set[offset + firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            set[offset + word] = ulong.MaxValue;
        }

        set[offset + lastWord] |= tail;
    }

    /// <summary>The first step that is allowed and in neither blocked set, below the limit; otherwise the limit.</summary>
    public static int FirstFree(ulong[] allowed, ulong[] blockedForAll, ulong[] blocked, int offset, int limit)
    {
        for (var word = 0; word < Words && word << 6 < limit; word++)
        {
            var free = allowed[word] & ~blockedForAll[word] & ~blocked[offset + word];
            if (free != 0)
            {
                return Math.Min(limit, (word << 6) + BitOperations.TrailingZeroCount(free));
            }
        }

        return limit;
    }
}
