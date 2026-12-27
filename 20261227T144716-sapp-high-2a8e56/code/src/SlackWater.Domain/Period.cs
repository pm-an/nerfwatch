namespace SlackWater.Domain;

/// <summary>A half-open stretch of time in UTC ticks. Ticks keep times at the edge of the calendar from overflowing.</summary>
internal readonly record struct Period(long From, long To)
{
    public bool Overlaps(Period other) => Math.Max(From, other.From) < Math.Min(To, other.To);

    public bool IsSeparatedFrom(Period other, TimeSpan gap) =>
        other.From - To >= gap.Ticks || From - other.To >= gap.Ticks;
}
