namespace SlackWater.Domain.Planning;

internal readonly record struct VisitTimes(Period Entry, Period Stay, Period Exit)
{
    public Period Whole => new(Entry.Start, Exit.End);

    public static VisitTimes Of(long arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival + stay.Ticks;
        return new VisitTimes(
            new Period(arrival - transit.Ticks, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + transit.Ticks));
    }

    public bool TransitOverlaps(Period period) => Entry.Overlaps(period) || Exit.Overlaps(period);
}
