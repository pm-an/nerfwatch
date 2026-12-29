namespace SlackWater.Domain;

/// <summary>When a ship uses the berth and the channel under the rules in force at its arrival.</summary>
internal readonly record struct VisitTimes(HarbourRules Rules, Period Stay)
{
    public Period TransitIn => new(Stay.From - Rules.Transit.Ticks, Stay.From);

    public Period TransitOut => new(Stay.To, Stay.To + Rules.Transit.Ticks);

    public Period Whole => Stay.Widen(Rules.Transit.Ticks);

    public bool SharesChannelWith(VisitTimes other) => TransitOverlaps(other.TransitIn) || TransitOverlaps(other.TransitOut);

    public bool TransitOverlaps(Period period) => TransitIn.Overlaps(period) || TransitOut.Overlaps(period);

    public bool IsTooCloseTo(VisitTimes other) => Stay.Widen(Rules.Turnaround.Ticks).Overlaps(other.Stay);
}
