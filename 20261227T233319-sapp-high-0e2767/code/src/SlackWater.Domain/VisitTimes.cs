namespace SlackWater.Domain;

/// <summary>The three parts of a visit: the transit in, the stay at the berth and the transit out.</summary>
public readonly record struct VisitTimes(Period Entry, Period Stay, Period Exit)
{
    public Period Whole => new(Entry.From, Exit.To);

    public static VisitTimes At(DateTimeOffset arrival, TimeSpan stay, HarbourRules rules)
    {
        var departure = arrival + stay;
        return new VisitTimes(
            new Period(arrival - rules.Transit, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + rules.Transit));
    }

    public bool UsesChannelDuring(Period period) => Entry.Overlaps(period) || Exit.Overlaps(period);

    public bool SharesChannelWith(VisitTimes other) =>
        UsesChannelDuring(other.Entry) || UsesChannelDuring(other.Exit);
}
