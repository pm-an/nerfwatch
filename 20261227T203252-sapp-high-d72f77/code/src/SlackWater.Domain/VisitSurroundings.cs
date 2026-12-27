namespace SlackWater.Domain;

/// <summary>One visit against the water, the closures and the other ships.</summary>
internal sealed class VisitSurroundings(Harbour harbour, Visit visit, (PlannedStay Stay, Transits Transits)[] others)
{
    private const decimal LengthFactor = 1.1m;

    public ArrivalAssessment At(long arrival)
    {
        var rules = harbour.RulesAt(arrival);
        var departure = arrival + visit.Stay.Ticks;
        var transits = Transits.Of(arrival, visit.Stay.Ticks, rules.Transit.Ticks);
        var common = Violations.None;
        decimal? stayLow = null;
        if (!harbour.Tides.Covers(transits.Inbound.Start, transits.Outbound.End))
        {
            common |= Violations.TideUnknown;
        }
        else
        {
            var channelLow = Math.Min(Lowest(transits.Inbound), Lowest(transits.Outbound));
            // Subtracting from the depth cannot overflow, however large the draught is.
            common |= visit.Draught > rules.ChannelDepth + channelLow - rules.UnderKeelClearance ? Violations.ChannelDepth : Violations.None;
            stayLow = harbour.Tides.Lowest(arrival, departure);
        }

        common |= IsChannelBusy(transits) ? Violations.ChannelBusy : Violations.None;
        common |= harbour.Closures.Any(transits.Overlaps) ? Violations.HarbourClosed : Violations.None;
        return new ArrivalAssessment(this, common, rules, new Span(arrival, departure), stayLow);
    }

    public Violations AtBerth(Berth berth, HarbourRules rules, Span stay, decimal? stayLow)
    {
        var found = Violations.None;
        // The first test keeps the multiplication in range.
        if (visit.VesselLength > berth.Length || visit.VesselLength * LengthFactor > berth.Length)
        {
            found |= Violations.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            found |= Violations.BerthPower;
        }

        if (stayLow is { } low && visit.Draught > berth.Depth + low - rules.BerthClearance)
        {
            found |= Violations.BerthDepth;
        }

        return IsOccupied(berth.Code, stay, rules.Turnaround.Ticks) ? found | Violations.BerthOccupied : found;
    }

    private decimal Lowest(Span span) => harbour.Tides.Lowest(span.Start, span.End);

    private bool IsOccupied(string berthCode, Span stay, long turnaround)
    {
        foreach (var (other, _) in others)
        {
            var arrival = other.Arrival.UtcTicks;
            var widened = new Span(arrival - turnaround, arrival + other.Stay.Ticks + turnaround);
            if (other.BerthCode == berthCode && widened.Overlaps(stay))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsChannelBusy(Transits transits)
    {
        foreach (var (_, other) in others)
        {
            if (transits.Overlaps(other))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>One arrival of a visit: the rules broken at any berth, and what each berth adds.</summary>
internal readonly record struct ArrivalAssessment(
    VisitSurroundings Surroundings,
    Violations AnyBerth,
    HarbourRules Rules,
    Span Stay,
    decimal? StayLowTide)
{
    public Violations At(Berth berth) => AnyBerth | Surroundings.AtBerth(berth, Rules, Stay, StayLowTide);
}
