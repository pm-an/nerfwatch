namespace SlackWater.Domain;

/// <summary>
/// The moments, one step apart, at which transits of one length can end. Transits that share a clock
/// can share one set of taken moments, even when requested arrivals are not whole steps apart.
/// </summary>
internal sealed record TransitClock(DateTimeOffset Start, TimeSpan Transit)
{
    public static TransitClock For(DateTimeOffset transitEnd, TimeSpan transit, DateTimeOffset origin, TimeSpan step) =>
        new(origin + TimeSpan.FromTicks((transitEnd - origin).Ticks % step.Ticks), transit);

    public int TickAt(DateTimeOffset transitEnd, TimeSpan step) => (int)((transitEnd - Start) / step);

    /// <summary>The ticks at which a transit would overlap the transit of another ship.</summary>
    public StepRange TakenBy(DateTimeOffset otherEnd, TimeSpan otherTransit, TimeSpan step) =>
        StepRange.Between(otherEnd - otherTransit, otherEnd + Transit, Start, step);
}
