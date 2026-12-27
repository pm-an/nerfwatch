namespace SlackWater.Domain;

/// <summary>Answers every rule of the harbour for one visit at one arrival.</summary>
internal sealed class HarbourRuleBook
{
    private const decimal BerthToVesselLength = 1.1m;

    private readonly HarbourRules[] _newestRulesFirst;
    private readonly Period[] _closures;
    private readonly BlockingStay[] _stays;
    private readonly TideCurve _tide;

    public HarbourRuleBook(HarbourState state)
    {
        _newestRulesFirst = [.. state.Rules.OrderByDescending(rules => rules.ValidFrom)];
        _closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        _stays = [.. state.PlannedStays.Select(ToBlockingStay)];
        _tide = new TideCurve(state.Tides);
        BerthsByPreference = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>The shortest berth first, then the lowest code: when several fit, the first one is taken.</summary>
    public Berth[] BerthsByPreference { get; }

    /// <summary>The visit under the rules in force at its arrival. Before the first version, that version counts.</summary>
    public PlacedVisit Place(Visit visit, long arrival) => new(visit, RulesAt(arrival), arrival);

    public IEnumerable<string> BrokenRules(PlacedVisit visit, Berth berth)
    {
        var tideIsKnown = TideIsKnown(visit);
        (string Code, bool Holds)[] rules =
        [
            (ViolationCodes.TideUnknown, tideIsKnown),
            (ViolationCodes.BerthLength, BerthIsLongEnough(visit, berth)),
            (ViolationCodes.BerthPower, BerthHasPower(visit, berth)),
            (ViolationCodes.ChannelDepth, !tideIsKnown || ChannelIsDeepEnough(visit)),
            (ViolationCodes.BerthDepth, !tideIsKnown || BerthIsDeepEnough(visit, berth)),
            (ViolationCodes.BerthOccupied, BerthIsFree(visit, berth)),
            (ViolationCodes.ChannelBusy, ChannelIsFree(visit)),
            (ViolationCodes.HarbourClosed, HarbourIsOpen(visit)),
        ];
        return rules.Where(rule => !rule.Holds).Select(rule => rule.Code);
    }

    /// <summary>Whether every rule holds that does not depend on the berth.</summary>
    public bool ChannelAllows(PlacedVisit visit) =>
        TideIsKnown(visit) && HarbourIsOpen(visit) && ChannelIsFree(visit) && ChannelIsDeepEnough(visit);

    /// <summary>Whether every rule holds that depends on the berth, for a visit with a known tide.</summary>
    public bool BerthAllows(PlacedVisit visit, Berth berth) =>
        BerthSuits(visit, berth) && BerthIsFree(visit, berth) && BerthIsDeepEnough(visit, berth);

    public IEnumerable<Guid> CallsInTransitDuring(Period closure) =>
        _stays.Where(stay => stay.Inbound.Overlaps(closure) || stay.Outbound.Overlaps(closure)).Select(stay => stay.CallId);

    private static bool BerthSuits(PlacedVisit visit, Berth berth) =>
        BerthIsLongEnough(visit, berth) && BerthHasPower(visit, berth);

    // The first comparison keeps the product of an absurd length within the range of a decimal.
    private static bool BerthIsLongEnough(PlacedVisit visit, Berth berth) =>
        visit.Visit.VesselLength <= berth.Length && visit.Visit.VesselLength * BerthToVesselLength <= berth.Length;

    private static bool BerthHasPower(PlacedVisit visit, Berth berth) => berth.HasShorePower || !visit.Visit.NeedsShorePower;

    private HarbourRules RulesAt(long moment) =>
        Array.Find(_newestRulesFirst, rules => rules.ValidFrom.UtcTicks <= moment) ?? _newestRulesFirst[^1];

    private BlockingStay ToBlockingStay(PlannedStay stay)
    {
        var arrival = stay.Arrival.UtcTicks;
        var transit = RulesAt(arrival).Transit.Ticks;
        var end = arrival + stay.Stay.Ticks;
        return new BlockingStay(
            stay.CallId, stay.BerthCode, new Period(arrival, end), new Period(arrival - transit, arrival), new Period(end, end + transit));
    }

    private bool TideIsKnown(PlacedVisit visit) => _tide.Covers(visit.Whole);

    private bool ChannelIsDeepEnough(PlacedVisit visit)
    {
        var lowest = Math.Min(_tide.LowestIn(visit.Inbound), _tide.LowestIn(visit.Outbound));
        return visit.Rules.ChannelDepth + lowest - visit.Rules.UnderKeelClearance >= visit.Visit.Draught;
    }

    private bool BerthIsDeepEnough(PlacedVisit visit, Berth berth) =>
        berth.Depth + _tide.LowestIn(visit.Stay) - visit.Rules.BerthClearance >= visit.Visit.Draught;

    private bool BerthIsFree(PlacedVisit visit, Berth berth)
    {
        var turnaround = visit.Rules.Turnaround.Ticks;
        var claimed = new Period(visit.Stay.Start - turnaround, visit.Stay.End + turnaround);
        return !Array.Exists(
            _stays, other => other.BerthCode == berth.Code && other.CallId != visit.Visit.CallId && claimed.Overlaps(other.Stay));
    }

    private bool ChannelIsFree(PlacedVisit visit) =>
        !Array.Exists(
            _stays,
            other => other.CallId != visit.Visit.CallId && (TransitOverlaps(visit, other.Inbound) || TransitOverlaps(visit, other.Outbound)));

    private bool HarbourIsOpen(PlacedVisit visit) => !Array.Exists(_closures, closure => TransitOverlaps(visit, closure));

    private static bool TransitOverlaps(PlacedVisit visit, Period other) =>
        visit.Inbound.Overlaps(other) || visit.Outbound.Overlaps(other);

    private sealed record BlockingStay(Guid CallId, string BerthCode, Period Stay, Period Inbound, Period Outbound);
}
