namespace SlackWater.Domain;

/// <summary>One visit on the time axis: the transit in, the stay and the transit out.</summary>
internal readonly record struct Movement(long Arrival, long Departure, long Transit)
{
    public static Movement Of(long arrival, TimeSpan stay, TimeSpan transit) => new(arrival, arrival + stay.Ticks, transit.Ticks);

    public Window Inbound => new(Arrival - Transit, Arrival);

    public Window Stay => new(Arrival, Departure);

    public Window Outbound => new(Departure, Departure + Transit);

    public Window Whole => new(Arrival - Transit, Departure + Transit);

    public bool TransitOverlaps(Window period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool SharesChannelWith(Movement other) => TransitOverlaps(other.Inbound) || TransitOverlaps(other.Outbound);

    public bool IsTooCloseTo(Movement other, long turnaround) =>
        other.Arrival < Departure + turnaround && Arrival < other.Departure + turnaround;
}
