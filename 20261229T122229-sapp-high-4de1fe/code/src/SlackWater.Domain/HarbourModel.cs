namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many arrivals.</summary>
internal sealed class HarbourModel
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideTable _tides;
    private readonly RuleBook _rules;
    private readonly Window[] _closures;
    private readonly (Guid CallId, string BerthCode, Movement Movement)[] _stays;

    public HarbourModel(HarbourState state)
    {
        _tides = new TideTable(state.Tides);
        _rules = new RuleBook(state.Rules);
        _closures = [.. state.Closures.Select(closure => Window.Of(closure.From, closure.To))];
        _stays = [.. state.PlannedStays.Select(stay =>
            (stay.CallId, stay.BerthCode, Movement.Of(stay.Arrival.UtcTicks, stay.Stay, _rules.At(stay.Arrival.UtcTicks).Transit)))];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>Shortest first, then lowest code: the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    /// <summary>Everything about an arrival that is the same for every berth.</summary>
    public Approach Approach(Visit visit, long arrival)
    {
        var rules = _rules.At(arrival);
        var movement = Movement.Of(arrival, visit.Stay, rules.Transit);
        var broken = Broken.None;
        decimal? lowestAtBerth = null;

        if (_tides.Lowest(movement.Whole) is null)
        {
            broken |= Broken.TideUnknown;
        }
        else
        {
            lowestAtBerth = _tides.Lowest(movement.Stay);
            if (IsTooShallow(rules, visit.Draught, movement.Inbound) || IsTooShallow(rules, visit.Draught, movement.Outbound))
            {
                broken |= Broken.ChannelDepth;
            }
        }

        if (_stays.Any(stay => stay.CallId != visit.CallId && movement.SharesChannelWith(stay.Movement)))
        {
            broken |= Broken.ChannelBusy;
        }

        if (_closures.Any(movement.TransitOverlaps))
        {
            broken |= Broken.HarbourClosed;
        }

        return new Approach(visit, movement, rules, lowestAtBerth, broken);
    }

    public Broken Check(in Approach approach, Berth berth)
    {
        var (visit, movement, rules, lowest, broken) = approach;

        // The first comparison keeps the multiplication away from lengths that would overflow it.
        if (visit.VesselLength > berth.Length || visit.VesselLength * BerthLengthFactor > berth.Length)
        {
            broken |= Broken.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            broken |= Broken.BerthPower;
        }

        if (lowest is { } tide && berth.Depth + tide - rules.BerthClearance < visit.Draught)
        {
            broken |= Broken.BerthDepth;
        }

        foreach (var stay in _stays)
        {
            if (stay.CallId != visit.CallId && stay.BerthCode == berth.Code && movement.IsTooCloseTo(stay.Movement, rules.Turnaround.Ticks))
            {
                broken |= Broken.BerthOccupied;
            }
        }

        return broken;
    }

    private bool IsTooShallow(HarbourRules rules, decimal draught, Window transit) =>
        transit.Start < transit.End && rules.ChannelDepth + _tides.Lowest(transit) - rules.UnderKeelClearance < draught;
}

internal readonly record struct Approach(Visit Visit, Movement Movement, HarbourRules Rules, decimal? LowestAtBerth, Broken Shared);
