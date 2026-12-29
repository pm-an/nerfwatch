namespace SlackWater.Domain;

/// <summary>A half-open period in UTC ticks. Ticks cannot overflow where a DateTimeOffset near its limits would.</summary>
internal readonly record struct Period(long From, long To)
{
    public bool Overlaps(Period other) => Math.Max(From, other.From) < Math.Min(To, other.To);

    public bool IsWithin(Period other) => other.From <= From && To <= other.To;

    public Period Widen(long margin) => new(From - margin, To + margin);
}
