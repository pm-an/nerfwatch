namespace SlackWater.Domain;

/// <summary>What the water, the channel and the closures say about one arrival, whatever the berth.</summary>
internal readonly record struct Approach(
    Movement Movement,
    HarbourRules Rules,
    bool TideKnown,
    bool ChannelDeepEnough,
    decimal LowestAtBerth,
    bool ChannelBusy,
    bool Closed)
{
    public bool Passable => TideKnown && ChannelDeepEnough && !ChannelBusy && !Closed;
}

/// <summary>A harbour state prepared for applying the rules to many arrivals.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideCurve _tides;
    private readonly IReadOnlyList<HarbourRules> _rules;
    private readonly Period[] _closures;
    private readonly (PlannedStay Plan, Movement Movement)[] _stays;

    public Harbour(HarbourState state)
    {
        _tides = new TideCurve(state.Tides);
        _rules = state.Rules;
        _closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        _stays =
        [
            .. state.PlannedStays.Select(plan =>
            {
                var arrival = plan.Arrival.UtcTicks;
                return (plan, Movement.Of(arrival, plan.Stay, RuleVersions.InForce(_rules, arrival).Transit));
            }),
        ];
    }

    public Approach Approach(Visit visit, long arrival)
    {
        var rules = RuleVersions.InForce(_rules, arrival);
        var movement = Movement.Of(arrival, visit.Stay, rules.Transit);
        var tideKnown = _tides.Covers(new Period(movement.Inbound.Start, movement.Outbound.End));
        return new Approach(
            movement,
            rules,
            tideKnown,
            tideKnown && IsChannelDeepEnough(visit, movement, rules),
            tideKnown ? _tides.Lowest(movement.Stay) : 0,
            _stays.Any(other => other.Plan.CallId != visit.CallId && movement.SharesChannelWith(other.Movement)),
            _closures.Any(movement.TransitOverlaps));
    }

    public List<string> BrokenRules(Visit visit, Berth berth, Approach approach)
    {
        var broken = new List<string>();
        AddWhen(!approach.TideKnown, ViolationCodes.TideUnknown);
        AddWhen(!IsLongEnough(berth, visit.VesselLength), ViolationCodes.BerthLength);
        AddWhen(visit.NeedsShorePower && !berth.HasShorePower, ViolationCodes.BerthPower);
        AddWhen(approach.TideKnown && !approach.ChannelDeepEnough, ViolationCodes.ChannelDepth);
        AddWhen(
            approach.TideKnown && !IsDeepEnough(visit, berth.Depth, approach.LowestAtBerth, approach.Rules.BerthClearance),
            ViolationCodes.BerthDepth);
        AddWhen(IsOccupied(visit, berth.Code, approach), ViolationCodes.BerthOccupied);
        AddWhen(approach.ChannelBusy, ViolationCodes.ChannelBusy);
        AddWhen(approach.Closed, ViolationCodes.HarbourClosed);
        return broken;

        void AddWhen(bool isBroken, string code)
        {
            if (isBroken)
            {
                broken.Add(code);
            }
        }
    }

    private bool IsChannelDeepEnough(Visit visit, Movement movement, HarbourRules rules)
    {
        var lowest = Math.Min(_tides.Lowest(movement.Inbound), _tides.Lowest(movement.Outbound));
        return IsDeepEnough(visit, rules.ChannelDepth, lowest, rules.UnderKeelClearance);
    }

    // Written without adding to the draught, which has no upper bound and could overflow.
    private static bool IsDeepEnough(Visit visit, decimal depth, decimal tide, decimal clearance) =>
        visit.Draught <= depth + tide - clearance;

    // The first comparison keeps the multiplication from overflowing on an absurd length.
    private static bool IsLongEnough(Berth berth, decimal vesselLength) =>
        vesselLength <= berth.Length && vesselLength * BerthLengthFactor <= berth.Length;

    private bool IsOccupied(Visit visit, string berthCode, Approach approach)
    {
        var turnaround = approach.Rules.Turnaround.Ticks;
        var stay = approach.Movement.Stay;
        var guarded = new Period(stay.Start - turnaround, stay.End + turnaround);
        return _stays.Any(other =>
            other.Plan.CallId != visit.CallId
            && other.Plan.BerthCode == berthCode
            && guarded.Overlaps(other.Movement.Stay));
    }
}
