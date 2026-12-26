using System.Numerics;

namespace SlackWater.Domain;

/// <summary>Sets of arrival steps as bits, <see cref="DayGrid.Words"/> words to a set.</summary>
internal static class StepSet
{
    public static void Add(ulong[] sets, int offset, int first, int last)
    {
        var from = offset + (first >> 6);
        var to = offset + (last >> 6);
        var head = ulong.MaxValue << (first & 63);
        var tail = ulong.MaxValue >> (63 - (last & 63));
        if (from == to)
        {
            sets[from] |= head & tail;
            return;
        }

        sets[from] |= head;
        for (var word = from + 1; word < to; word++)
        {
            sets[word] = ulong.MaxValue;
        }

        sets[to] |= tail;
    }

    /// <summary>The first step of a set, or <see cref="DayGrid.Steps"/> when it is empty.</summary>
    public static int First(ulong[] set)
    {
        for (var word = 0; word < DayGrid.Words; word++)
        {
            if (set[word] != 0)
            {
                return (word * 64) + BitOperations.TrailingZeroCount(set[word]);
            }
        }

        return DayGrid.Steps;
    }

    public static long FloorDivide(long value, long divisor)
    {
        var quotient = value / divisor;
        return value % divisor < 0 ? quotient - 1 : quotient;
    }
}
