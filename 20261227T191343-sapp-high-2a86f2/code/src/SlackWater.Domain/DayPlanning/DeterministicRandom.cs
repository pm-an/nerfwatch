namespace SlackWater.Domain.DayPlanning;

/// <summary>A xorshift generator with a fixed seed, so that the same input always gives the same plan on every runtime.</summary>
internal sealed class DeterministicRandom(ulong seed = 0x9E3779B97F4A7C15)
{
    private ulong state = seed;

    public int Below(int limit) => (int)((NextBits() >> 32) * (ulong)limit >> 32);

    public double Fraction() => (NextBits() >> 11) * (1.0 / (1UL << 53));

    private ulong NextBits()
    {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        return state;
    }
}
