namespace SlackWater.Domain;

/// <summary>The three parts of a visit: the transit in, the stay at the berth and the transit out.</summary>
public readonly record struct VisitTimes(Interval Entry, Interval Stay, Interval Exit)
{
    public Interval Whole => new(Entry.Start, Exit.End);

    public static VisitTimes At(long arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival + stay.Ticks;
        return new VisitTimes(
            new Interval(arrival - transit.Ticks, arrival),
            new Interval(arrival, departure),
            new Interval(departure, departure + transit.Ticks));
    }

    public bool TransitOverlaps(Interval period) => Entry.Overlaps(period) || Exit.Overlaps(period);

    public bool SharesChannelWith(VisitTimes other) => TransitOverlaps(other.Entry) || TransitOverlaps(other.Exit);
}
