using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A set of arrival steps, one bit each: the search asks millions of times for the first free step.</summary>
internal sealed class StepSet
{
    private const int WordBits = 64;
    private const int Words = (ArrivalSteps.Count + WordBits - 1) / WordBits;

    private readonly ulong[] _words = new ulong[Words];

    public void Add(int step) => _words[step / WordBits] |= 1UL << (step % WordBits);

    public void Clear() => Array.Clear(_words);

    /// <summary>Adds the steps of a range as far as they lie between the two limits, all ends included.</summary>
    public void AddRange(int first, int last, int lowest, int highest)
    {
        first = first < lowest ? lowest : first;
        last = last > highest ? highest : last;
        if (first > last)
        {
            return;
        }

        var firstWord = first / WordBits;
        var lastWord = last / WordBits;
        var head = ulong.MaxValue << (first % WordBits);
        var tail = ulong.MaxValue >> (WordBits - 1 - (last % WordBits));
        if (firstWord == lastWord)
        {
            _words[firstWord] |= head & tail;
            return;
        }

        _words[firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            _words[word] = ulong.MaxValue;
        }

        _words[lastWord] |= tail;
    }

    /// <summary>The first step in the set, or the number of steps when it is empty.</summary>
    public int First
    {
        get
        {
            var word = Array.FindIndex(_words, bits => bits != 0);
            return word < 0 ? ArrivalSteps.Count : (word * WordBits) + BitOperations.TrailingZeroCount(_words[word]);
        }
    }

    public bool Contains(int step) => (_words[step / WordBits] & (1UL << (step % WordBits))) != 0;

    /// <summary>The first step of this set that is in neither of the others and lies before the limit, or the limit.</summary>
    public int FirstOutside(StepSet blocked, StepSet alsoBlocked, int limit)
    {
        for (var word = 0; word * WordBits < limit; word++)
        {
            var free = _words[word] & ~(blocked._words[word] | alsoBlocked._words[word]);
            if (free != 0)
            {
                return Math.Min(limit, (word * WordBits) + BitOperations.TrailingZeroCount(free));
            }
        }

        return limit;
    }
}
