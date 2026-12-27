using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>A set of arrival steps, one bit each.</summary>
internal sealed class StepSet
{
    private const int WordBits = 64;

    private readonly ulong[] _words = new ulong[(ArrivalSteps.Count + WordBits - 1) / WordBits];

    public int Count { get; private set; }

    public void Add(int step)
    {
        _words[step / WordBits] |= 1UL << step;
        Count++;
    }

    public void Clear() => Array.Clear(_words);

    /// <summary>Marks every step from first to last. Steps outside the set's range are ignored.</summary>
    public void Block(long first, long last)
    {
        var from = (int)Math.Max(first, 0);
        var to = (int)Math.Min(last, ArrivalSteps.Count - 1);
        if (from > to)
        {
            return;
        }

        var (low, high) = (from / WordBits, to / WordBits);
        var head = ulong.MaxValue << from;
        var tail = ulong.MaxValue >> (WordBits - 1 - (to % WordBits));
        if (low == high)
        {
            _words[low] |= head & tail;
            return;
        }

        _words[low] |= head;
        for (var word = low + 1; word < high; word++)
        {
            _words[word] = ulong.MaxValue;
        }

        _words[high] |= tail;
    }

    /// <summary>The first step in this set at or after the given one, or -1.</summary>
    public int FirstFrom(int step)
    {
        for (var word = step / WordBits; word < _words.Length; word++)
        {
            var open = word == step / WordBits ? _words[word] & (ulong.MaxValue << step) : _words[word];
            if (open != 0)
            {
                return (word * WordBits) + BitOperations.TrailingZeroCount(open);
            }
        }

        return -1;
    }

    /// <summary>The first step in this set that neither other set holds, or -1.</summary>
    public int FirstOutside(StepSet channel, StepSet berth)
    {
        for (var word = 0; word < _words.Length; word++)
        {
            var free = _words[word] & ~(channel._words[word] | berth._words[word]);
            if (free != 0)
            {
                return (word * WordBits) + BitOperations.TrailingZeroCount(free);
            }
        }

        return -1;
    }
}
