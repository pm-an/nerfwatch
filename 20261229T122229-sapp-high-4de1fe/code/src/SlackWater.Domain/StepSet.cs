using System.Numerics;

namespace SlackWater.Domain;

/// <summary>Bit sets over the arrival steps of a call, several of them side by side in one array.</summary>
internal static class StepSet
{
    public const int Words = (PlanningGrid.LastStep / 64) + 1;

    public static void Add(ulong[] bits, int set, int step) => bits[(set * Words) + (step / 64)] |= 1UL << (step % 64);

    public static bool Contains(ulong[] bits, int set, int step) => (bits[(set * Words) + (step / 64)] & (1UL << (step % 64))) != 0;

    public static void AddRange(ulong[] bits, int set, int first, int last)
    {
        var start = set * Words;
        var (low, high) = (first / 64, last / 64);
        for (var word = low; word <= high; word++)
        {
            var mask = ulong.MaxValue;
            if (word == low)
            {
                mask <<= first % 64;
            }

            if (word == high)
            {
                mask &= ulong.MaxValue >> (63 - (last % 64));
            }

            bits[start + word] |= mask;
        }
    }

    /// <summary>
    /// The first step in the range that fits the berth and is blocked neither there nor in the channel, or -1.
    /// </summary>
    public static int FirstFree(ulong[] fits, ulong[] channel, ulong[] berths, int berth, int from, int limit)
    {
        var start = berth * Words;
        for (var word = from / 64; word <= limit / 64; word++)
        {
            var free = fits[start + word] & ~(channel[word] | berths[start + word]);
            if (word == from / 64)
            {
                free &= ulong.MaxValue << (from % 64);
            }

            if (free != 0)
            {
                var step = (word * 64) + BitOperations.TrailingZeroCount(free);
                return step <= limit ? step : -1;
            }
        }

        return -1;
    }
}
