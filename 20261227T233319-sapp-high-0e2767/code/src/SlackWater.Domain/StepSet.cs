using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A set of 5-minute steps, one bit for each step.</summary>
internal sealed class StepSet(int steps)
{
    private const int WordBits = 64;

    // One spare word, so that a read that starts in the last word stays inside the array.
    private readonly ulong[] _words = new ulong[((steps + WordBits - 1) / WordBits) + 1];

    public void Clear() => Array.Clear(_words);

    /// <summary>Adds the steps of the range that lie within the set.</summary>
    public void Add(StepRange range)
    {
        var first = Math.Max(range.First, 0);
        var last = Math.Min(range.Last, steps - 1);
        if (first > last)
        {
            return;
        }

        var (firstWord, lastWord) = (first / WordBits, last / WordBits);
        var fromFirst = ulong.MaxValue << (first % WordBits);
        var upToLast = ulong.MaxValue >> (WordBits - 1 - (last % WordBits));
        if (firstWord == lastWord)
        {
            _words[firstWord] |= fromFirst & upToLast;
            return;
        }

        _words[firstWord] |= fromFirst;
        _words.AsSpan((firstWord + 1)..lastWord).Fill(ulong.MaxValue);
        _words[lastWord] |= upToLast;
    }

    /// <summary>Removes every step that is in the other set, where step 0 here is the given step there.</summary>
    public void RemoveAll(StepSet other, int start)
    {
        var (word, shift) = (start / WordBits, start % WordBits);
        for (var index = 0; index < _words.Length - 1; index++, word++)
        {
            var low = other._words[word] >> shift;
            // The second shift is split in two, because a shift by 64 would do nothing instead of clearing the word.
            var high = other._words[word + 1] << 1 << (WordBits - 1 - shift);
            _words[index] &= ~(low | high);
        }
    }

    public int? First() => FirstShared(this, 0);

    /// <summary>The first step from the given one on that is in both sets, or null.</summary>
    public int? FirstShared(StepSet other, int from)
    {
        if (from >= steps)
        {
            return null;
        }

        var index = from / WordBits;
        var word = _words[index] & other._words[index] & (ulong.MaxValue << (from % WordBits));
        while (word == 0)
        {
            if (++index == _words.Length)
            {
                return null;
            }

            word = _words[index] & other._words[index];
        }

        return (index * WordBits) + BitOperations.TrailingZeroCount(word);
    }
}
