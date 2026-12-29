using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A set of arrival steps, small enough to search word by word.</summary>
internal sealed class StepSet
{
    private readonly ulong[] _words = new ulong[(ArrivalSteps.Count + 63) / 64];

    public void Add(int step) => _words[step >> 6] |= 1UL << step;

    /// <summary>The first step at or after the given one, or -1.</summary>
    public int Next(int from)
    {
        if (from > ArrivalSteps.Last)
        {
            return -1;
        }

        var index = from >> 6;
        var word = _words[index] & (~0UL << from);
        while (word == 0)
        {
            if (++index == _words.Length)
            {
                return -1;
            }

            word = _words[index];
        }

        return (index << 6) + BitOperations.TrailingZeroCount(word);
    }
}
