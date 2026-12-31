namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many visits against it.</summary>
internal sealed class HarbourModel
{
    private const decimal LengthMargin = 1.1m;

    private readonly TideCurve _tides;
    private readonly Period[] _closures;
    private readonly (Guid CallId, string BerthCode, Passage Passage)[] _planned;

    public HarbourModel(HarbourState state)
    {
        _tides = new TideCurve(state.Tides);
        Rules = new RuleBook(state.Rules);
        _closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        _planned = [.. state.PlannedStays.Select(stay => (stay.CallId, stay.BerthCode, Rules.PassageOf(stay.Arrival.UtcTicks, stay.Stay)))];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>Shortest first, then by code: the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public RuleBook Rules { get; }

    public List<string> Violations(Visit visit, Berth berth, long arrival)
    {
        var rules = Rules.InForceAt(arrival);
        var passage = Passage.Of(arrival, visit.Stay, rules.Transit);
        var tideKnown = _tides.Covers(passage.Visit);
        var broken = new List<string>();

        AddIf(!tideKnown, ViolationCodes.TideUnknown);
        AddIf(visit.VesselLength > berth.Length || visit.VesselLength * LengthMargin > berth.Length, ViolationCodes.BerthLength);
        AddIf(visit.NeedsShorePower && !berth.HasShorePower, ViolationCodes.BerthPower);
        AddIf(tideKnown && !ChannelDeepEnough(visit, rules, passage), ViolationCodes.ChannelDepth);
        AddIf(tideKnown && visit.Draught > berth.Depth + _tides.LowestDuring(passage.Stay) - rules.BerthClearance, ViolationCodes.BerthDepth);
        AddIf(BerthOccupied(visit.CallId, berth.Code, passage.Stay, rules.Turnaround), ViolationCodes.BerthOccupied);
        AddIf(ChannelBusy(visit.CallId, passage), ViolationCodes.ChannelBusy);
        AddIf(_closures.Any(passage.TransitOverlaps), ViolationCodes.HarbourClosed);
        return broken;

        void AddIf(bool isBroken, string code)
        {
            if (isBroken)
            {
                broken.Add(code);
            }
        }
    }

    private bool ChannelDeepEnough(Visit visit, HarbourRules rules, Passage passage)
    {
        var lowest = Math.Min(_tides.LowestDuring(passage.Inbound), _tides.LowestDuring(passage.Outbound));
        return visit.Draught <= rules.ChannelDepth + lowest - rules.UnderKeelClearance;
    }

    private bool BerthOccupied(Guid callId, string berthCode, Period stay, TimeSpan turnaround)
    {
        var guarded = new Period(stay.Start - turnaround.Ticks, stay.End + turnaround.Ticks);
        return _planned.Any(other => other.CallId != callId && other.BerthCode == berthCode && guarded.Overlaps(other.Passage.Stay));
    }

    private bool ChannelBusy(Guid callId, Passage passage) => _planned.Any(other =>
        other.CallId != callId && (passage.TransitOverlaps(other.Passage.Inbound) || passage.TransitOverlaps(other.Passage.Outbound)));
}
