using System.Numerics;

namespace SlackWater.Domain.Planning;

/// <summary>A set of arrival steps as bits in a span of <see cref="Words"/> words.</summary>
internal static class StepSet
{
    public const int Words = (ArrivalSteps.Count + 63) / 64;

    public static void Add(Span<ulong> set, int first, int last)
    {
        var firstWord = first >> 6;
        var lastWord = last >> 6;
        var head = ulong.MaxValue << (first & 63);
        var tail = ulong.MaxValue >> (63 - (last & 63));
        if (firstWord == lastWord)
        {
            set[firstWord] |= head & tail;
            return;
        }

        set[firstWord] |= head;
        set[(firstWord + 1)..lastWord].Fill(ulong.MaxValue);
        set[lastWord] |= tail;
    }

    /// <summary>The first step that is free and blocked by neither set, or -1.</summary>
    public static int First(ReadOnlySpan<ulong> free, ReadOnlySpan<ulong> blocked, ReadOnlySpan<ulong> alsoBlocked)
    {
        for (var word = 0; word < Words; word++)
        {
            var open = free[word] & ~blocked[word] & ~alsoBlocked[word];
            if (open != 0)
            {
                return (word << 6) + BitOperations.TrailingZeroCount(open);
            }
        }

        return -1;
    }
}
