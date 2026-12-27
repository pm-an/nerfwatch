namespace SlackWater.Domain;

/// <summary>What one visit takes of the harbour: the way in, the stay and the way out.</summary>
internal readonly record struct Passage(Interval Inbound, Interval Stay, Interval Outbound, long Turnaround)
{
    public static Passage Of(DateTimeOffset arrival, TimeSpan stay, HarbourRules rules)
    {
        var start = arrival.UtcTicks;
        var end = start + stay.Ticks;
        var transit = rules.Transit.Ticks;
        return new Passage(new Interval(start - transit, start), new Interval(start, end), new Interval(end, end + transit), rules.Turnaround.Ticks);
    }

    public bool TransitOverlaps(Interval period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool SharesChannelWith(Passage other) => TransitOverlaps(other.Inbound) || TransitOverlaps(other.Outbound);

    public bool IsTooCloseTo(Passage other) => Stay.GapTo(other.Stay) < Turnaround;
}
