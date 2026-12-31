namespace SlackWater.Domain;

/// <summary>One visit in time under the rules valid at its arrival: in through the channel, alongside, and out again.</summary>
internal sealed record Passage(HarbourRules Rules, Period Inbound, Period Alongside, Period Outbound)
{
    /// <summary>The lowest tide in both transits, or null when the tide is not known for the whole visit.</summary>
    public decimal? LowestInChannel { get; private init; }

    /// <summary>The lowest tide during the stay, or null when the tide is not known for the whole visit.</summary>
    public decimal? LowestAtBerth { get; private init; }

    public static Passage Of(HarbourRules rules, DateTimeOffset arrival, TimeSpan stay)
    {
        var departure = arrival.Shift(stay);
        return new(
            rules,
            new(arrival.Shift(-rules.Transit), arrival),
            new(arrival, departure),
            new(departure, departure.Shift(rules.Transit)));
    }

    public Passage WithTide(TideCurve tide) =>
        tide.LowestIn(Inbound) is { } inbound && tide.LowestIn(Alongside) is { } alongside && tide.LowestIn(Outbound) is { } outbound
            ? this with { LowestInChannel = Math.Min(inbound, outbound), LowestAtBerth = alongside }
            : this;

    public bool TransitOverlaps(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool SharesChannelWith(Passage other) => TransitOverlaps(other.Inbound) || TransitOverlaps(other.Outbound);
}
