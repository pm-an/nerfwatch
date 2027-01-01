namespace SlackWater.Domain.DayPlanning;

/// <summary>A xorshift generator: the same numbers for every run, on every version of .NET.</summary>
internal sealed class SearchRandom(ulong seed)
{
    private ulong _state = seed;

    public int Below(int limit) => (int)((Next() >> 32) * (ulong)limit >> 32);

    /// <summary>Above 0 and at most 1.</summary>
    public double Fraction() => ((Next() >> 11) + 1) * (1.0 / (1UL << 53));

    private ulong Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 7;
        _state ^= _state << 17;
        return _state;
    }
}
