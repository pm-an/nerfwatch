namespace SlackWater.Domain;

/// <summary>
/// Counts work instead of time, so that the search stops at the same point on every machine.
/// One unit is about one step of the innermost loop.
/// </summary>
internal sealed class Effort(long limit)
{
    private long _spent;

    public bool IsLeft => _spent < limit;

    /// <summary>The share of the limit already spent, from 0 to 1.</summary>
    public double Progress => Math.Min(1, (double)_spent / limit);

    public void Spend(int units) => _spent += units;
}
