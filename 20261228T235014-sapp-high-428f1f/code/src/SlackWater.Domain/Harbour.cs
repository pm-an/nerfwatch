namespace SlackWater.Domain;

/// <summary>The harbour rules applied to one state of the harbour.</summary>
internal sealed class Harbour
{
    private const decimal LengthMargin = 1.1m;

    private readonly TideCurve tide;
    private readonly IReadOnlyList<HarbourRules> rules;
    private readonly Period[] closures;
    private readonly (PlannedStay Stay, VisitTimes Times)[] planned;

    public Harbour(HarbourState state)
    {
        tide = new TideCurve(state.Tides);
        rules = state.Rules;
        closures = [.. state.Closures.Select(closure => Period.Between(closure.From, closure.To))];
        planned = [.. state.PlannedStays.Select(stay => (stay, VisitTimes.At(stay.Arrival, stay.Stay, state.Rules)))];
        BerthsByPreference = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    public IReadOnlyList<Berth> BerthsByPreference { get; }

    public HarbourRules RulesAt(long arrival) => rules.InForceAt(arrival);

    public bool Allows(Visit visit, Berth berth, long arrival) => !BrokenRules(visit, berth, arrival).Any();

    public IEnumerable<string> BrokenRules(Visit visit, Berth berth, long arrival)
    {
        var inForce = RulesAt(arrival);
        var times = VisitTimes.At(arrival, visit.Stay.Ticks, inForce.Transit.Ticks);
        return WaterAndBerthRules(visit, berth, inForce, times).Concat(TrafficRules(visit, berth, inForce, times));
    }

    private IEnumerable<string> WaterAndBerthRules(Visit visit, Berth berth, HarbourRules inForce, VisitTimes times)
    {
        var tideKnown = tide.Covers(times.Whole);
        if (!tideKnown)
        {
            yield return ViolationCodes.TideUnknown;
        }

        if (IsTooShort(berth, visit.VesselLength))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (tideKnown && (IsTooShallow(times.TransitIn) || IsTooShallow(times.TransitOut)))
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (tideKnown && berth.Depth + tide.LowestDuring(times.Stay) - inForce.BerthClearance < visit.Draught)
        {
            yield return ViolationCodes.BerthDepth;
        }

        bool IsTooShallow(Period transit) =>
            inForce.ChannelDepth + tide.LowestDuring(transit) - inForce.UnderKeelClearance < visit.Draught;
    }

    private IEnumerable<string> TrafficRules(Visit visit, Berth berth, HarbourRules inForce, VisitTimes times)
    {
        var others = planned.Where(other => other.Stay.CallId != visit.CallId);
        var turnaround = inForce.Turnaround.Ticks;
        var berthNeeded = new Period(times.Stay.Start - turnaround, times.Stay.End + turnaround);
        if (others.Any(other => other.Stay.BerthCode == berth.Code && other.Times.Stay.Overlaps(berthNeeded)))
        {
            yield return ViolationCodes.BerthOccupied;
        }

        if (others.Any(other => times.UsesChannelDuring(other.Times.TransitIn) || times.UsesChannelDuring(other.Times.TransitOut)))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (closures.Any(times.UsesChannelDuring))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    /// <summary>A vessel longer than the berth is refused first, so that the margin cannot overflow.</summary>
    private static bool IsTooShort(Berth berth, decimal vesselLength) =>
        vesselLength > berth.Length || vesselLength * LengthMargin > berth.Length;
}
