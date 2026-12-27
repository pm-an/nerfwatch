namespace SlackWater.Domain.DayPlanning;

/// <summary>An xorshift generator that starts from the same state every time, on every version of .NET.</summary>
internal sealed class RepeatableRandom
{
    private const double FractionUnit = 1.0 / (1UL << 53);

    private ulong state = 88172645463325252UL;

    public int Below(int limit) => (int)((Next() >> 33) % (ulong)limit);

    /// <summary>A number from 0 up to, but not including, 1.</summary>
    public double Fraction() => (Next() >> 11) * FractionUnit;

    private ulong Next()
    {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        return state;
    }
}
