namespace SlackWater.Domain;

/// <summary>The time a planned stay takes: the way in, at the berth and the way out.</summary>
internal readonly record struct Occupation(Guid CallId, string BerthCode, Period Inbound, Period Moored, Period Outbound)
{
    public static Occupation Of(PlannedStay stay, HarbourRules rules)
    {
        var arrival = stay.Arrival.UtcTicks;
        var departure = arrival + stay.Stay.Ticks;
        var transit = rules.Transit.Ticks;
        return new Occupation(
            stay.CallId,
            stay.BerthCode,
            new Period(arrival - transit, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + transit));
    }

    public bool UsesChannelDuring(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool IsTooCloseTo(Period moored, long turnaround) =>
        moored.Start < Moored.End + turnaround && Moored.Start < moored.End + turnaround;
}
