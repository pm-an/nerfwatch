namespace SlackWater.Domain;

/// <summary>The rules of the harbour applied to one state.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideTable _tides;
    private readonly Period[] _closures;
    private readonly (PlannedStay Stay, Movement Movement)[] _traffic;

    public Harbour(HarbourState state)
    {
        _tides = new TideTable(state.Tides);
        Rules = new RuleBook(state.Rules);
        _closures = [.. state.Closures.Select(Period.Of)];
        _traffic = [.. state.PlannedStays.Select(stay => (stay, Rules.MovementOf(stay)))];
    }

    public RuleBook Rules { get; }

    public List<string> BrokenRules(Visit visit, Berth berth, long arrival)
    {
        var rules = Rules.At(arrival);
        var movement = Movement.Of(arrival, visit.Stay, rules);
        var tideKnown = _tides.Covers(movement.Whole);
        (string Code, bool Broken)[] findings =
        [
            (ViolationCodes.TideUnknown, !tideKnown),
            (ViolationCodes.BerthLength, !IsLongEnough(berth, visit)),
            (ViolationCodes.BerthPower, !HasPower(berth, visit)),
            (ViolationCodes.ChannelDepth, tideKnown && !IsChannelDeep(visit, rules, movement)),
            (ViolationCodes.BerthDepth, tideKnown && !IsBerthDeep(visit, berth, rules, movement)),
            (ViolationCodes.BerthOccupied, !IsBerthFree(visit, berth, rules, movement)),
            (ViolationCodes.ChannelBusy, !IsChannelFree(visit, movement)),
            (ViolationCodes.HarbourClosed, !IsOpen(movement)),
        ];
        return [.. findings.Where(finding => finding.Broken).Select(finding => finding.Code)];
    }

    /// <summary>True when the berth itself suits the ship, at any time.</summary>
    public static bool Suits(Visit visit, Berth berth) => IsLongEnough(berth, visit) && HasPower(berth, visit);

    /// <summary>True when the rules that do not depend on the berth hold.</summary>
    public bool AllowsTransits(Visit visit, long arrival)
    {
        var rules = Rules.At(arrival);
        var movement = Movement.Of(arrival, visit.Stay, rules);
        return _tides.Covers(movement.Whole)
            && IsOpen(movement)
            && IsChannelFree(visit, movement)
            && IsChannelDeep(visit, rules, movement);
    }

    /// <summary>True when the rules about time at the berth hold, given that the transits are allowed.</summary>
    public bool AllowsStay(Visit visit, Berth berth, long arrival)
    {
        var rules = Rules.At(arrival);
        var movement = Movement.Of(arrival, visit.Stay, rules);
        return IsBerthFree(visit, berth, rules, movement) && IsBerthDeep(visit, berth, rules, movement);
    }

    // The first comparison keeps an absurdly long ship from overflowing the multiplication.
    private static bool IsLongEnough(Berth berth, Visit visit) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * BerthLengthFactor <= berth.Length;

    private static bool HasPower(Berth berth, Visit visit) => berth.HasShorePower || !visit.NeedsShorePower;

    private bool IsChannelDeep(Visit visit, HarbourRules rules, Movement movement)
    {
        var lowest = Math.Min(_tides.Lowest(movement.WayIn), _tides.Lowest(movement.WayOut));
        return visit.Draught <= rules.ChannelDepth + lowest - rules.UnderKeelClearance;
    }

    private bool IsBerthDeep(Visit visit, Berth berth, HarbourRules rules, Movement movement) =>
        visit.Draught <= berth.Depth + _tides.Lowest(movement.Stay) - rules.BerthClearance;

    private bool IsBerthFree(Visit visit, Berth berth, HarbourRules rules, Movement movement)
    {
        foreach (var other in _traffic)
        {
            if (other.Stay.BerthCode == berth.Code
                && other.Stay.CallId != visit.CallId
                && movement.Stay.IsCloserThan(rules.Turnaround.Ticks, other.Movement.Stay))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsChannelFree(Visit visit, Movement movement)
    {
        foreach (var other in _traffic)
        {
            if (other.Stay.CallId != visit.CallId && movement.TransitOverlaps(other.Movement))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsOpen(Movement movement)
    {
        foreach (var closure in _closures)
        {
            if (movement.TransitOverlaps(closure))
            {
                return false;
            }
        }

        return true;
    }
}
