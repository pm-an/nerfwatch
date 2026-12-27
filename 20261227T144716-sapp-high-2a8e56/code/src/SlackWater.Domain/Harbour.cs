namespace SlackWater.Domain;

/// <summary>Answers the single questions behind the harbour rules for one state.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly HarbourRules[] _rules;
    private readonly Period[] _closures;
    private readonly (PlannedStay Planned, Passage Passage)[] _planned;

    public Harbour(HarbourState state)
    {
        Tide = new TideCurve(state.Tides);
        _rules = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];
        _closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        _planned = [.. state.PlannedStays.Select(planned => (planned, PassageOf(planned.Arrival.UtcTicks, planned.Stay)))];
    }

    public TideCurve Tide { get; }

    /// <summary>The rules valid at the arrival, or the first ones for an arrival before all of them.</summary>
    public HarbourRules RulesAt(long arrival) =>
        Array.FindLast(_rules, rules => rules.ValidFrom.UtcTicks <= arrival) ?? _rules[0];

    public Passage PassageOf(long arrival, TimeSpan stay) => Passage.At(arrival, stay, RulesAt(arrival).Transit);

    /// <summary>Whether the ship can pass the channel both ways, whatever its berth.</summary>
    public bool AllowsPassage(Passage passage, Visit visit, HarbourRules rules) =>
        Tide.Covers(passage.Whole)
        && IsOpen(passage)
        && IsChannelFree(passage, visit.CallId)
        && IsChannelDeepEnough(passage, visit, rules);

    /// <summary>Whether the berth can take the ship, given a passage the tide covers.</summary>
    public bool AllowsStay(Berth berth, Passage passage, Visit visit, HarbourRules rules) =>
        IsLongEnough(berth, visit)
        && HasPowerFor(berth, visit)
        && IsBerthFree(berth.Code, passage, visit.CallId, rules)
        && IsBerthDeepEnough(berth, passage, visit, rules);

    public static bool IsLongEnough(Berth berth, Visit visit) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * BerthLengthFactor <= berth.Length;

    public static bool HasPowerFor(Berth berth, Visit visit) => berth.HasShorePower || !visit.NeedsShorePower;

    public bool IsChannelDeepEnough(Passage passage, Visit visit, HarbourRules rules)
    {
        var lowest = Math.Min(Tide.LowestDuring(passage.Entry), Tide.LowestDuring(passage.Exit));
        return rules.ChannelDepth + lowest - rules.UnderKeelClearance >= visit.Draught;
    }

    public bool IsBerthDeepEnough(Berth berth, Passage passage, Visit visit, HarbourRules rules) =>
        berth.Depth + Tide.LowestDuring(passage.Stay) - rules.BerthClearance >= visit.Draught;

    public bool IsBerthFree(string berthCode, Passage passage, Guid callId, HarbourRules rules) =>
        !_planned.Any(other => other.Planned.CallId != callId
            && other.Planned.BerthCode == berthCode
            && !passage.Stay.IsSeparatedFrom(other.Passage.Stay, rules.Turnaround));

    public bool IsChannelFree(Passage passage, Guid callId) =>
        !_planned.Any(other => other.Planned.CallId != callId && passage.MeetsInChannel(other.Passage));

    public bool IsOpen(Passage passage) => !Array.Exists(_closures, passage.MovesDuring);
}
