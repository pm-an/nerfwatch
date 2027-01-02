namespace SlackWater.Domain.Planning;

/// <summary>A small random source with a fixed start, so that the same input always gives the same plan.</summary>
internal sealed class Dice
{
    private ulong state = 0x9E3779B97F4A7C15;

    public int Roll(int sides) => (int)((Next() >> 33) % (ulong)sides);

    public double Fraction() => (Next() >> 11) * (1.0 / (1UL << 53));

    public bool Chance(double chance) => Fraction() < chance;

    private ulong Next()
    {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        return state;
    }
}
