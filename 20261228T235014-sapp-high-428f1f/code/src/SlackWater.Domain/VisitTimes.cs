namespace SlackWater.Domain;

/// <summary>When a ship uses the channel and the berth.</summary>
public readonly record struct VisitTimes(Period TransitIn, Period Stay, Period TransitOut)
{
    public Period Whole => new(TransitIn.Start, TransitOut.End);

    public static VisitTimes At(DateTimeOffset arrival, TimeSpan stay, IReadOnlyList<HarbourRules> rules) =>
        At(arrival.UtcTicks, stay.Ticks, rules.InForceAt(arrival.UtcTicks).Transit.Ticks);

    public bool UsesChannelDuring(Period period) => TransitIn.Overlaps(period) || TransitOut.Overlaps(period);

    internal static VisitTimes At(long arrival, long stay, long transit)
    {
        var departure = arrival + stay;
        return new(new(arrival - transit, arrival), new(arrival, departure), new(departure, departure + transit));
    }
}
