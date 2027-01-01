namespace SlackWater.Domain;

/// <summary>The way in, the stay and the way out of one visit.</summary>
public readonly record struct VisitTimes(Interval Inbound, Interval Stay, Interval Outbound)
{
    public Interval Whole => new(Inbound.From, Outbound.To);

    public static VisitTimes Of(DateTimeOffset arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival + stay;
        return new VisitTimes(
            new Interval(arrival - transit, arrival),
            new Interval(arrival, departure),
            new Interval(departure, departure + transit));
    }

    public bool TransitOverlaps(Interval other) => Inbound.Overlaps(other) || Outbound.Overlaps(other);
}
