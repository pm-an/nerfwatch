namespace SlackWater.Domain;

/// <summary>A harbour state prepared for many checks: the one place that knows the rules of a visit.</summary>
internal sealed class HarbourWatch
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideCurve tide;
    private readonly HarbourRules[] rules;
    private readonly TimeRange[] closures;
    private readonly OtherStay[] others;

    public HarbourWatch(HarbourState state)
    {
        tide = new TideCurve(state.Tides);
        rules = [.. state.Rules.OrderBy(version => version.ValidFrom)];
        closures = [.. state.Closures.Select(closure => new TimeRange(closure.From.UtcTicks, closure.To.UtcTicks))];
        others = [.. state.PlannedStays.Select(Place)];
    }

    /// <summary>The version valid at the arrival. Before the first version starts, that first one is all there is.</summary>
    public HarbourRules RulesAt(long arrival) =>
        Array.FindLast(rules, version => version.ValidFrom.UtcTicks <= arrival) ?? rules[0];

    public VisitTimes TimesOf(TimeSpan stay, long arrival)
    {
        var transit = RulesAt(arrival).Transit.Ticks;
        var departure = arrival + stay.Ticks;
        return new VisitTimes(
            new TimeRange(arrival - transit, arrival),
            new TimeRange(arrival, departure),
            new TimeRange(departure, departure + transit));
    }

    public static bool IsLongEnough(Berth berth, Visit visit) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * BerthLengthFactor <= berth.Length;

    public static bool HasPowerFor(Berth berth, Visit visit) => berth.HasShorePower || !visit.NeedsShorePower;

    public bool IsTideKnown(VisitTimes times) => tide.Covers(times.Whole);

    /// <summary>Compares by subtraction, because a draught may be close to the largest decimal.</summary>
    public bool IsChannelDeepEnough(Visit visit, VisitTimes times, HarbourRules inForce)
    {
        var lowest = Math.Min(tide.LowestIn(times.Entry), tide.LowestIn(times.Exit));
        return inForce.ChannelDepth + lowest - inForce.UnderKeelClearance >= visit.Draught;
    }

    public decimal LowestDuringStay(VisitTimes times) => tide.LowestIn(times.Stay);

    public static bool IsBerthDeepEnough(Berth berth, Visit visit, decimal lowestTide, HarbourRules inForce) =>
        berth.Depth + lowestTide - inForce.BerthClearance >= visit.Draught;

    public bool IsBerthFree(string berthCode, Guid callId, VisitTimes times, HarbourRules inForce)
    {
        var needed = times.Stay.Widen(inForce.Turnaround.Ticks);
        return !Array.Exists(others, other =>
            other.CallId != callId && other.BerthCode == berthCode && needed.Overlaps(other.Times.Stay));
    }

    public bool IsChannelFree(Guid callId, VisitTimes times) =>
        !Array.Exists(others, other => other.CallId != callId && times.SharesChannelWith(other.Times));

    public bool IsOpen(VisitTimes times) => !Array.Exists(closures, times.PassesDuring);

    private OtherStay Place(PlannedStay stay) =>
        new(stay.CallId, stay.BerthCode, TimesOf(stay.Stay, stay.Arrival.UtcTicks));

    private sealed record OtherStay(Guid CallId, string BerthCode, VisitTimes Times);
}
