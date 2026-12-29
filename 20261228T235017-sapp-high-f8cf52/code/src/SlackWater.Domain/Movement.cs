namespace SlackWater.Domain;

/// <summary>The three periods of a visit: the way in, the stay and the way out.</summary>
internal readonly record struct Movement(Period Inbound, Period Stay, Period Outbound)
{
    public static Movement Of(long arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival + stay.Ticks;
        return new(
            new Period(arrival - transit.Ticks, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + transit.Ticks));
    }

    public bool TransitOverlaps(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool SharesChannelWith(Movement other) => TransitOverlaps(other.Inbound) || TransitOverlaps(other.Outbound);
}
