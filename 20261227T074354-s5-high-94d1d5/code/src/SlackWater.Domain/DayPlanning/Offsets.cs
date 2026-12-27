using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>Bit sets over the arrival offsets: 0 up to and including 48 hours, in 5-minute steps.</summary>
internal static class Offsets
{
    public const int Count = (48 * 12) + 1;
    public const int Words = (Count + 63) / 64;
    public const int StepMinutes = 5;
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(StepMinutes);

    public static void Add(ulong[] sets, int start, int first, int last)
    {
        var firstWord = first >> 6;
        var lastWord = last >> 6;
        var head = ulong.MaxValue << (first & 63);
        var tail = ulong.MaxValue >> (63 - (last & 63));
        if (firstWord == lastWord)
        {
            sets[start + firstWord] |= head & tail;
            return;
        }

        sets[start + firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            sets[start + word] = ulong.MaxValue;
        }

        sets[start + lastWord] |= tail;
    }

    /// <summary>The first offset that is open and in neither blocked set, or -1.</summary>
    public static int FirstFree(ulong[] open, ulong[] blocked, int channelStart, int berthStart)
    {
        for (var word = 0; word < Words; word++)
        {
            var free = open[word] & ~(blocked[channelStart + word] | blocked[berthStart + word]);
            if (free != 0)
            {
                return (word << 6) + BitOperations.TrailingZeroCount(free);
            }
        }

        return -1;
    }
}
