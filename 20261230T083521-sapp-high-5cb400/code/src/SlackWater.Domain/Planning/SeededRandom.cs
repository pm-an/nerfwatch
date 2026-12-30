namespace SlackWater.Domain.Planning;

/// <summary>A fixed xorshift sequence: the same input must give the same plan on every runtime.</summary>
internal sealed class SeededRandom
{
    private ulong _state = 0x9E3779B97F4A7C15;

    public int Below(int bound) => (int)(Next() % (ulong)bound);

    /// <summary>A number in (0, 1].</summary>
    public double Fraction() => ((Next() >> 11) + 1) * (1.0 / (1UL << 53));

    private ulong Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 7;
        _state ^= _state << 17;
        return _state;
    }
}
