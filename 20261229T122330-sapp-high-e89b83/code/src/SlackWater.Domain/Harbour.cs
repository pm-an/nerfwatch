namespace SlackWater.Domain;

/// <summary>A harbour state prepared for many checks. All rules of a visit are decided here.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideTable _tides;
    private readonly HarbourRules[] _rules;
    private readonly Period[] _closures;
    private readonly OtherStay[] _others;

    public Harbour(HarbourState state)
    {
        _tides = new TideTable(state.Tides);
        _rules = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];
        _closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        _others = [.. state.PlannedStays.Select(stay =>
            new OtherStay(stay.CallId, stay.BerthCode, TimesOf(stay.Arrival.UtcTicks, stay.Stay)))];
        BerthsByPreference = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>The berths in the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> BerthsByPreference { get; }

    public VisitTimes TimesOf(long arrival, TimeSpan stay) =>
        new(RulesAt(arrival), new Period(arrival, arrival + stay.Ticks));

    public IEnumerable<string> BrokenRules(Visit visit, Berth berth, VisitTimes times) =>
        BrokenChannelRules(visit, times).Concat(BrokenBerthRules(visit, berth, times));

    /// <summary>The broken rules that are the same for every berth.</summary>
    public IEnumerable<string> BrokenChannelRules(Visit visit, VisitTimes times)
    {
        if (!_tides.Covers(times.Whole))
        {
            yield return ViolationCodes.TideUnknown;
        }
        else if (LowestInTransit(times) + times.Rules.ChannelDepth - times.Rules.UnderKeelClearance < visit.Draught)
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (OthersThan(visit).Any(other => times.SharesChannelWith(other.Times)))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (_closures.Any(times.TransitOverlaps))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    /// <summary>The broken rules that depend on the berth.</summary>
    public IEnumerable<string> BrokenBerthRules(Visit visit, Berth berth, VisitTimes times)
    {
        if (!IsLongEnough(berth, visit))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (_tides.Covers(times.Whole) && _tides.Lowest(times.Stay) + berth.Depth - times.Rules.BerthClearance < visit.Draught)
        {
            yield return ViolationCodes.BerthDepth;
        }

        if (OthersThan(visit).Any(other => other.BerthCode == berth.Code && times.IsTooCloseTo(other.Times)))
        {
            yield return ViolationCodes.BerthOccupied;
        }
    }

    /// <summary>The first comparison keeps the product of an absurd vessel length from overflowing.</summary>
    private static bool IsLongEnough(Berth berth, Visit visit) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * BerthLengthFactor <= berth.Length;

    private decimal LowestInTransit(VisitTimes times) =>
        Math.Min(_tides.Lowest(times.TransitIn), _tides.Lowest(times.TransitOut));

    private IEnumerable<OtherStay> OthersThan(Visit visit) => _others.Where(other => other.CallId != visit.CallId);

    public HarbourRules RulesAt(long arrival) =>
        Array.FindLast(_rules, rules => rules.ValidFrom.UtcTicks <= arrival) ?? _rules[0];

    private sealed record OtherStay(Guid CallId, string BerthCode, VisitTimes Times);
}
