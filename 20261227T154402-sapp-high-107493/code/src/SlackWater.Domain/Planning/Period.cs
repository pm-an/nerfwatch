namespace SlackWater.Domain.Planning;

/// <summary>A half-open period in UTC ticks. Ticks cannot overflow near the ends of the calendar.</summary>
internal readonly record struct Period(long Start, long End)
{
    public bool Overlaps(Period other) => Start < other.End && other.Start < End;
}

internal readonly record struct Movement(Period Inbound, Period Berthed, Period Outbound)
{
    public static Movement Of(long arrival, long stay, long transit) => new(
        new Period(arrival - transit, arrival),
        new Period(arrival, arrival + stay),
        new Period(arrival + stay, arrival + stay + transit));

    public bool TransitOverlaps(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);
}
