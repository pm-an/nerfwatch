namespace SlackWater.Domain;

/// <summary>
/// A half-open range of UTC ticks. Plain ticks keep sums beyond the years that <see cref="DateTimeOffset"/> can hold harmless.
/// </summary>
internal readonly record struct TimeRange(long From, long To)
{
    public bool Overlaps(TimeRange other) => Math.Max(From, other.From) < Math.Min(To, other.To);

    public TimeRange Widen(long margin) => new(From - margin, To + margin);
}
