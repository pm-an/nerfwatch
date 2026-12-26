using System.Numerics;

namespace SlackWater.Domain;

/// <summary>The arrivals a call may take: whole steps after the requested arrival, one bit each.</summary>
internal static class ArrivalSteps
{
    public const int Count = 577;

    /// <summary>What leaving a call out costs, as if it came this late.</summary>
    public const int LeftOut = 864;

    public const int WordShift = 6;
    public const int WordBits = 1 << WordShift;
    public const int BitMask = WordBits - 1;
    public const int Words = (Count + BitMask) >> WordShift;
    public const long Ticks = 5 * TimeSpan.TicksPerMinute;

    public static int RoundUp(long ticks) => (int)((ticks + Ticks - 1) / Ticks);

    /// <summary>The first set step from the given one on, or <see cref="Count"/>.</summary>
    public static int NextSet(ulong[] steps, int from)
    {
        var word = from >> WordShift;
        var bits = steps[word] & (ulong.MaxValue << from);
        while (bits == 0)
        {
            if (++word == Words)
            {
                return Count;
            }

            bits = steps[word];
        }

        return (word << WordShift) + BitOperations.TrailingZeroCount(bits);
    }
}
