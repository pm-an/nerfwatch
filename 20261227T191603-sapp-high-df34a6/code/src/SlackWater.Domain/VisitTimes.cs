namespace SlackWater.Domain;

/// <summary>When a ship is in the channel and when it is at its berth.</summary>
public sealed record VisitTimes(Period Inbound, Period Berthed, Period Outbound)
{
    public Period Whole => new(Inbound.From, Outbound.To);

    public static VisitTimes For(DateTimeOffset arrival, TimeSpan stay, HarbourRules rules)
    {
        var departure = arrival.Shift(stay);
        return new VisitTimes(
            new Period(arrival.Shift(-rules.Transit), arrival),
            new Period(arrival, departure),
            new Period(departure, departure.Shift(rules.Transit)));
    }

    public static VisitTimes For(PlannedStay stay, IReadOnlyList<HarbourRules> versions) =>
        For(stay.Arrival, stay.Stay, versions.InForceAt(stay.Arrival));

    public bool TransitOverlaps(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);
}
