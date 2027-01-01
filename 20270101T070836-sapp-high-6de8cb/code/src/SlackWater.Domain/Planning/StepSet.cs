using System.Numerics;

namespace SlackWater.Domain.Planning;

/// <summary>A set of arrival steps, one bit for each.</summary>
internal sealed class StepSet
{
    public static readonly int Count = (int)(VisitPlanner.SearchWindow / VisitPlanner.Step) + 1;

    private readonly ulong[] words = new ulong[(Count + 63) / 64];

    public void Add(int step) => words[step >> 6] |= 1UL << step;

    public void Fill() => Array.Fill(words, ulong.MaxValue);

    /// <summary>Removes the steps from first to last, both included.</summary>
    public void Remove(int first, int last)
    {
        var firstWord = first >> 6;
        var lastWord = last >> 6;
        var head = ulong.MaxValue << first;
        var tail = ulong.MaxValue >> (63 - (last & 63));
        if (firstWord == lastWord)
        {
            words[firstWord] &= ~(head & tail);
            return;
        }

        words[firstWord] &= ~head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            words[word] = 0;
        }

        words[lastWord] &= ~tail;
    }

    public int First(int from) => FirstCommon(this, from);

    /// <summary>The first step from the given one that is in both sets, or Count when there is none.</summary>
    public int FirstCommon(StepSet other, int from)
    {
        if (from >= Count)
        {
            return Count;
        }

        var word = from >> 6;
        var bits = words[word] & other.words[word] & (ulong.MaxValue << from);
        while (bits == 0)
        {
            if (++word == words.Length)
            {
                return Count;
            }

            bits = words[word] & other.words[word];
        }

        return Math.Min(Count, (word << 6) + BitOperations.TrailingZeroCount(bits));
    }
}
