namespace SlackWater.Domain;

/// <summary>What one visit takes from the harbour: the channel twice and a berth in between.</summary>
public sealed record Passage(HarbourRules Rules, Period Inbound, Period Stay, Period Outbound)
{
    public Period Whole => new(Inbound.From, Outbound.To);

    public static Passage Of(IReadOnlyList<HarbourRules> versions, DateTimeOffset arrival, TimeSpan stay)
    {
        var rules = InForce(versions, arrival);
        var arrives = arrival.UtcTicks;
        var leaves = arrives + stay.Ticks;
        return new Passage(
            rules,
            new Period(arrives - rules.Transit.Ticks, arrives),
            new Period(arrives, leaves),
            new Period(leaves, leaves + rules.Transit.Ticks));
    }

    public bool UsesChannelDuring(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool SharesChannelWith(Passage other) => UsesChannelDuring(other.Inbound) || UsesChannelDuring(other.Outbound);

    private static HarbourRules InForce(IReadOnlyList<HarbourRules> versions, DateTimeOffset arrival) =>
        versions.Where(version => version.ValidFrom <= arrival).MaxBy(version => version.ValidFrom)
        ?? versions.MinBy(version => version.ValidFrom)
        ?? throw new ArgumentException("A harbour needs at least one version of its rules.", nameof(versions));
}
