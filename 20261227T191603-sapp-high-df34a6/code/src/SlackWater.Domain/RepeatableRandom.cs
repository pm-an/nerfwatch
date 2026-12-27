namespace SlackWater.Domain;

/// <summary>Numbers that look random and are the same in every run, on every version of .NET (xorshift).</summary>
internal sealed class RepeatableRandom
{
    private const double UnitOfDouble = 1.0 / (1UL << 53);

    private ulong state = 0x9E3779B97F4A7C15;

    /// <summary>A whole number from 0 up to but not including the limit.</summary>
    public int Below(int limit) => (int)((Next() >> 33) % (ulong)limit);

    /// <summary>A number from 0 up to but not including 1.</summary>
    public double Fraction() => (Next() >> 11) * UnitOfDouble;

    private ulong Next()
    {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        return state;
    }
}
