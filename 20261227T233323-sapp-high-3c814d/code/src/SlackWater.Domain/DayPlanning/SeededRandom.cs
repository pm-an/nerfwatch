namespace SlackWater.Domain.DayPlanning;

/// <summary>A xorshift generator: the same plan on every runtime.</summary>
internal sealed class SeededRandom(ulong seed)
{
    private ulong _state = seed;

    public int Below(int limit) => (int)(Next() % (ulong)limit);

    /// <summary>Between 0 (excluded) and 1 (included).</summary>
    public double Unit() => ((Next() >> 11) + 1) * (1.0 / (1UL << 53));

    /// <summary>Shuffles the first entries of both arrays in the same way.</summary>
    public void Shuffle<T>(int[] values, int count, T[] companions)
    {
        for (var index = count - 1; index > 0; index--)
        {
            var other = Below(index + 1);
            (values[index], values[other]) = (values[other], values[index]);
            (companions[index], companions[other]) = (companions[other], companions[index]);
        }
    }

    private ulong Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 7;
        _state ^= _state << 17;
        return _state;
    }
}
