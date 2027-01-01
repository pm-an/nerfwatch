namespace SlackWater.Domain;

/// <summary>A harbour state prepared for asking many questions about it.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthPerVesselLength = 1.1m;

    private readonly Berth[] _berths;
    private readonly TideCurve _tide;
    private readonly Interval[] _closures;
    private readonly (PlannedStay Stay, VisitTimes Times)[] _planned;

    public Harbour(HarbourState state)
    {
        Rules = new RuleBook(state.Rules);
        _berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        _tide = new TideCurve(state.Tides);
        _closures = [.. state.Closures.Select(closure => Interval.Between(closure.From, closure.To))];
        _planned = [.. state.PlannedStays.Select(stay => (stay, Rules.TimesOf(stay)))];
    }

    public RuleBook Rules { get; }

    /// <summary>In the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> Berths => _berths;

    public int IndexOf(Berth berth) => Array.IndexOf(_berths, berth);

    public IReadOnlyList<string> Violations(Visit visit, Berth berth, long arrival)
    {
        var rules = Rules.InForceAt(arrival);
        var times = VisitTimes.At(arrival, visit.Stay, rules.Transit);
        var tideIsKnown = _tide.Covers(times.Whole);
        (string Code, bool Holds)[] outcomes =
        [
            (ViolationCodes.TideUnknown, tideIsKnown),
            (ViolationCodes.BerthLength, IsLongEnough(berth, visit)),
            (ViolationCodes.BerthPower, HasPowerFor(berth, visit)),
            (ViolationCodes.ChannelDepth, !tideIsKnown || ChannelIsDeepEnough(visit, times, rules)),
            (ViolationCodes.BerthDepth, !tideIsKnown || IsDeepEnough(berth, visit, _tide.LowestIn(times.Stay), rules)),
            (ViolationCodes.BerthOccupied, BerthIsFree(berth, visit, times.Stay, rules)),
            (ViolationCodes.ChannelBusy, ChannelIsFree(visit, times)),
            (ViolationCodes.HarbourClosed, HarbourIsOpen(times)),
        ];
        return [.. outcomes.Where(outcome => !outcome.Holds).Select(outcome => outcome.Code)];
    }

    /// <summary>The berths where the visit breaks no rule, in order of preference.</summary>
    public IEnumerable<Berth> ValidBerths(Visit visit, long arrival)
    {
        var rules = Rules.InForceAt(arrival);
        var times = VisitTimes.At(arrival, visit.Stay, rules.Transit);
        if (!_tide.Covers(times.Whole) || !HarbourIsOpen(times) || !ChannelIsFree(visit, times) || !ChannelIsDeepEnough(visit, times, rules))
        {
            return [];
        }

        var lowestTide = _tide.LowestIn(times.Stay);
        return _berths.Where(berth =>
            IsLongEnough(berth, visit)
            && HasPowerFor(berth, visit)
            && IsDeepEnough(berth, visit, lowestTide, rules)
            && BerthIsFree(berth, visit, times.Stay, rules));
    }

    // Dividing the berth and subtracting the clearance keeps a vessel of any size inside the range of decimal.
    private static bool IsLongEnough(Berth berth, Visit visit) => berth.Length / BerthLengthPerVesselLength >= visit.VesselLength;

    private static bool HasPowerFor(Berth berth, Visit visit) => berth.HasShorePower || !visit.NeedsShorePower;

    private static bool IsDeepEnough(Berth berth, Visit visit, decimal lowestTide, HarbourRules rules) =>
        berth.Depth + lowestTide - rules.BerthClearance >= visit.Draught;

    private bool ChannelIsDeepEnough(Visit visit, VisitTimes times, HarbourRules rules) =>
        rules.ChannelDepth + Math.Min(_tide.LowestIn(times.Entry), _tide.LowestIn(times.Exit)) - rules.UnderKeelClearance >= visit.Draught;

    private bool BerthIsFree(Berth berth, Visit visit, Interval stay, HarbourRules rules)
    {
        var withTurnaround = new Interval(stay.Start - rules.Turnaround.Ticks, stay.End + rules.Turnaround.Ticks);
        return !_planned.Any(other =>
            other.Stay.BerthCode == berth.Code && other.Stay.CallId != visit.CallId && other.Times.Stay.Overlaps(withTurnaround));
    }

    private bool ChannelIsFree(Visit visit, VisitTimes times) =>
        !_planned.Any(other => other.Stay.CallId != visit.CallId && other.Times.SharesChannelWith(times));

    private bool HarbourIsOpen(VisitTimes times) => !_closures.Any(times.TransitOverlaps);
}
