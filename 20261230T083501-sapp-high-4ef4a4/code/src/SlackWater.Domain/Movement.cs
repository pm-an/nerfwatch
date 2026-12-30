namespace SlackWater.Domain;

/// <summary>One visit in time: the way in, the stay and the way out.</summary>
internal readonly record struct Movement(Period WayIn, Period Stay, Period WayOut)
{
    public static Movement Of(long arrival, TimeSpan stay, HarbourRules rules)
    {
        var departure = arrival + stay.Ticks;
        var transit = rules.Transit.Ticks;
        return new Movement(
            new Period(arrival - transit, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + transit));
    }

    public Period Whole => new(WayIn.Start, WayOut.End);

    public bool TransitOverlaps(Period period) => WayIn.Overlaps(period) || WayOut.Overlaps(period);

    public bool TransitOverlaps(Movement other) => TransitOverlaps(other.WayIn) || TransitOverlaps(other.WayOut);
}
