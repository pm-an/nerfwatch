using System.Numerics;

namespace SlackWater.Domain;

/// <summary>Sets of arrival steps as bits, several of them side by side in one array.</summary>
internal static class StepMask
{
    public const int Words = (ArrivalSteps.Count + 63) / 64;

    public static void Add(ulong[] mask, int offset, int from, int to)
    {
        var first = from >> 6;
        var last = to >> 6;
        var head = ulong.MaxValue << (from & 63);
        var tail = ulong.MaxValue >> (63 - (to & 63));
        if (first == last)
        {
            mask[offset + first] |= head & tail;
            return;
        }

        mask[offset + first] |= head;
        for (var word = first + 1; word < last; word++)
        {
            mask[offset + word] = ulong.MaxValue;
        }

        mask[offset + last] |= tail;
    }

    /// <summary>The first open step at a berth from a given one on, or -1.</summary>
    public static int NextOpen(ulong[] open, int berth, int from)
    {
        var start = berth * Words;
        var head = ulong.MaxValue << (from & 63);
        for (var word = from >> 6; word < Words; word++)
        {
            var found = open[start + word] & head;
            if (found != 0)
            {
                return (word * 64) + BitOperations.TrailingZeroCount(found);
            }

            head = ulong.MaxValue;
        }

        return -1;
    }

    /// <summary>The first step that is open at a berth and blocked neither by the channel nor by the berth, or -1.</summary>
    public static int FirstFree(ulong[] open, ulong[] blocked, int berth)
    {
        var openAt = berth * Words;
        var blockedAt = (berth + 1) * Words;
        for (var word = 0; word < Words; word++)
        {
            var free = open[openAt + word] & ~blocked[word] & ~blocked[blockedAt + word];
            if (free != 0)
            {
                return (word * 64) + BitOperations.TrailingZeroCount(free);
            }
        }

        return -1;
    }
}
