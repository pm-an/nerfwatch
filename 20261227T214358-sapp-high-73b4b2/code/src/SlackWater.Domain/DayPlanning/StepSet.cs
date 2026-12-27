using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>Sets of arrival steps as bit masks, several of which may share one array.</summary>
internal static class StepSet
{
    public static readonly int Words = (ArrivalGrid.Count + 63) / 64;

    public static void Add(ulong[] sets, int offset, int step) => sets[offset + (step >> 6)] |= 1UL << step;

    public static void AddRange(ulong[] sets, int offset, int first, int last)
    {
        var firstWord = first >> 6;
        var lastWord = last >> 6;
        var head = ulong.MaxValue << first;
        var tail = ulong.MaxValue >> (63 - (last & 63));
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

    /// <summary>The first allowed step that neither mask blocks, or -1.</summary>
    public static int FirstFree(ulong[] allowed, int offset, ulong[] blocked, ulong[] alsoBlocked)
    {
        for (var word = 0; word < Words; word++)
        {
            var free = allowed[offset + word] & ~(blocked[word] | alsoBlocked[offset + word]);
            if (free != 0)
            {
                return (word * 64) + BitOperations.TrailingZeroCount(free);
            }
        }

        return -1;
    }
}
