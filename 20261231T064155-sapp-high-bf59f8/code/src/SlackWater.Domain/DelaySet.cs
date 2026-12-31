using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A set of delay steps, one bit each.</summary>
internal static class DelaySet
{
    private const int WordBits = 64;

    public static ulong[] Empty(int size) => new ulong[(size + WordBits - 1) / WordBits];

    public static void Add(ulong[] set, int delay) => set[delay / WordBits] |= 1UL << (delay % WordBits);

    public static void AddRange(ulong[] set, int first, int last)
    {
        if (first > last)
        {
            return;
        }

        var (firstWord, lastWord) = (first / WordBits, last / WordBits);
        var head = ulong.MaxValue << (first % WordBits);
        var tail = ulong.MaxValue >> (WordBits - 1 - (last % WordBits));
        if (firstWord == lastWord)
        {
            set[firstWord] |= head & tail;
            return;
        }

        set[firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            set[word] = ulong.MaxValue;
        }

        set[lastWord] |= tail;
    }

    /// <summary>The smallest delay that is allowed and not blocked by either set, or -1.</summary>
    public static int FirstFree(ulong[] allowed, ulong[] blocked, ulong[] alsoBlocked)
    {
        for (var word = 0; word < allowed.Length; word++)
        {
            var free = allowed[word] & ~(blocked[word] | alsoBlocked[word]);
            if (free != 0)
            {
                return (word * WordBits) + BitOperations.TrailingZeroCount(free);
            }
        }

        return -1;
    }
}
