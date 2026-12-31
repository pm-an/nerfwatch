namespace SlackWater.Domain;

/// <summary>A stretch of UTC ticks that includes its start and excludes its end.</summary>
/// <remarks>Ticks instead of dates, so that moments near the ends of the calendar cannot overflow.</remarks>
internal readonly record struct Period(long Start, long End)
{
    public bool Overlaps(Period other) => Start < other.End && other.Start < End;
}

/// <summary>A stay at a berth together with the two times it needs the channel.</summary>
internal readonly record struct Passage(Period Stay, Period Inbound, Period Outbound)
{
    public static Passage Of(long arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival + stay.Ticks;
        return new(new(arrival, departure), new(arrival - transit.Ticks, arrival), new(departure, departure + transit.Ticks));
    }

    public Period Visit => new(Inbound.Start, Outbound.End);

    public bool TransitOverlaps(Period other) => Inbound.Overlaps(other) || Outbound.Overlaps(other);
}
