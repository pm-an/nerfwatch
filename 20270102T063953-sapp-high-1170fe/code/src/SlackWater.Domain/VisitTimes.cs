namespace SlackWater.Domain;

/// <summary>When a visit uses the channel and the berth.</summary>
public readonly record struct VisitTimes(Period Entry, Period Stay, Period Exit)
{
    public static VisitTimes Of(DateTimeOffset arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival.Shift(stay);
        return new VisitTimes(
            new Period(arrival.Shift(-transit), arrival),
            new Period(arrival, departure),
            new Period(departure, departure.Shift(transit)));
    }

    public Period Whole => new(Entry.From, Exit.To);

    public bool PassesDuring(Period period) => Entry.Overlaps(period) || Exit.Overlaps(period);

    public bool SharesChannelWith(VisitTimes other) => PassesDuring(other.Entry) || PassesDuring(other.Exit);
}
