namespace SlackWater.Domain;

/// <summary>When a visit uses the channel and the berth, under the rules in force at its arrival.</summary>
internal readonly record struct VisitTimes(Period Inbound, Period Berthed, Period Outbound, HarbourRules Rules)
{
    public static VisitTimes Of(long arrival, TimeSpan stay, HarbourRules rules)
    {
        var departure = arrival + stay.Ticks;
        var transit = rules.Transit.Ticks;
        return new(new(arrival - transit, arrival), new(arrival, departure), new(departure, departure + transit), rules);
    }

    public Period Whole => new(Inbound.Start, Outbound.End);

    public bool TransitsOverlap(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);
}
