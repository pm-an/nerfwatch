namespace SlackWater.Domain;

/// <summary>A harbour state prepared for many questions about where and when a ship fits.</summary>
internal sealed class Harbour
{
    // The specification gives this factor without a rule version, so it is not part of the harbour rules.
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideCurve _tide;
    private readonly HarbourRules[] _rules;
    private readonly Period[] _closures;
    private readonly (Guid CallId, string BerthCode, VisitTimes Times)[] _stays;

    public Harbour(HarbourState state)
    {
        _tide = new TideCurve(state.Tides);
        _rules = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];
        _closures = [.. state.Closures.Select(Period.Of)];
        _stays = [.. state.PlannedStays.Select(stay => (stay.CallId, stay.BerthCode, TimesOf(stay.Arrival.UtcTicks, stay.Stay)))];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>The berths in the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public VisitTimes TimesOf(long arrival, TimeSpan stay)
    {
        var rules = RulesAt(arrival);
        var departure = arrival + stay.Ticks;
        return new VisitTimes(
            rules,
            new Period(arrival - rules.Transit.Ticks, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + rules.Transit.Ticks));
    }

    public IReadOnlyList<string> BrokenRules(Visit visit, Berth berth, VisitTimes times)
    {
        var tideKnown = _tide.Covers(times.Whole);
        (string Code, bool Holds)[] rules =
        [
            (ViolationCodes.TideUnknown, tideKnown),
            (ViolationCodes.BerthLength, IsLongEnough(berth, visit)),
            (ViolationCodes.BerthPower, HasPowerFor(berth, visit)),
            (ViolationCodes.ChannelDepth, !tideKnown || IsChannelDeepEnough(visit, times)),
            (ViolationCodes.BerthDepth, !tideKnown || IsDeepEnough(berth, visit, times)),
            (ViolationCodes.BerthOccupied, IsBerthFree(berth, visit, times)),
            (ViolationCodes.ChannelBusy, IsChannelFree(visit, times)),
            (ViolationCodes.HarbourClosed, IsOpen(times)),
        ];
        return [.. rules.Where(rule => !rule.Holds).Select(rule => rule.Code)];
    }

    /// <summary>The indexes of the berths a ship can use at these times, none when it cannot pass the channel.</summary>
    public IEnumerable<int> FittingBerths(Visit visit, VisitTimes times) =>
        CanPass(visit, times) ? Enumerable.Range(0, Berths.Count).Where(berth => Fits(Berths[berth], visit, times)) : [];

    private bool CanPass(Visit visit, VisitTimes times) =>
        _tide.Covers(times.Whole) && IsOpen(times) && IsChannelFree(visit, times) && IsChannelDeepEnough(visit, times);

    private bool Fits(Berth berth, Visit visit, VisitTimes times) =>
        IsLongEnough(berth, visit)
        && HasPowerFor(berth, visit)
        && IsBerthFree(berth, visit, times)
        && IsDeepEnough(berth, visit, times);

    private HarbourRules RulesAt(long arrival) =>
        Array.FindLast(_rules, rules => rules.ValidFrom.UtcTicks <= arrival) ?? _rules[0];

    private static bool IsLongEnough(Berth berth, Visit visit) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * BerthLengthFactor <= berth.Length;

    private static bool HasPowerFor(Berth berth, Visit visit) => berth.HasShorePower || !visit.NeedsShorePower;

    private bool IsChannelDeepEnough(Visit visit, VisitTimes times)
    {
        var depth = times.Rules.ChannelDepth - times.Rules.UnderKeelClearance;
        return IsAfloat(visit, depth, times.Inbound) && IsAfloat(visit, depth, times.Outbound);
    }

    private bool IsDeepEnough(Berth berth, Visit visit, VisitTimes times) =>
        IsAfloat(visit, berth.Depth - times.Rules.BerthClearance, times.Alongside);

    private bool IsAfloat(Visit visit, decimal usableDepth, Period period) =>
        usableDepth + _tide.LowestDuring(period) >= visit.Draught;

    private bool IsBerthFree(Berth berth, Visit visit, VisitTimes times) =>
        !Array.Exists(_stays, stay => stay.CallId != visit.CallId && stay.BerthCode == berth.Code && times.CrowdsBerthOf(stay.Times));

    private bool IsChannelFree(Visit visit, VisitTimes times) =>
        !Array.Exists(_stays, stay => stay.CallId != visit.CallId && times.SharesChannelWith(stay.Times));

    private bool IsOpen(VisitTimes times) => !Array.Exists(_closures, times.MovesDuring);
}
