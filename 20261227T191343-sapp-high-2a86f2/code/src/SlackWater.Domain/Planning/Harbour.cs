namespace SlackWater.Domain.Planning;

/// <summary>A harbour state prepared for checking many slots against the rules.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideCurve tides;
    private readonly RulesHistory rules;
    private readonly Period[] closures;
    private readonly OtherStay[] stays;

    public Harbour(HarbourState state)
    {
        tides = new TideCurve(state.Tides);
        rules = new RulesHistory(state.Rules);
        closures = [.. state.Closures.Select(Period.Of)];
        stays = [.. state.PlannedStays.Select(stay => new OtherStay(stay.CallId, stay.BerthCode, rules.TimesOf(stay)))];
    }

    public HarbourRules RulesAt(long arrival) => rules.At(arrival);

    /// <summary>Broken rules that do not depend on the berth.</summary>
    public IEnumerable<string> FairwayViolations(Visit visit, long arrival)
    {
        var inForce = RulesAt(arrival);
        var times = VisitTimes.Of(arrival, visit.Stay, inForce.Transit);
        if (!tides.Covers(times.Whole))
        {
            yield return ViolationCodes.TideUnknown;
        }
        else if (inForce.ChannelDepth + LowestInTransit(times) - inForce.UnderKeelClearance < visit.Draught)
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (Array.Exists(stays, other => other.CallId != visit.CallId
            && (times.TransitOverlaps(other.Times.Entry) || times.TransitOverlaps(other.Times.Exit))))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (Array.Exists(closures, times.TransitOverlaps))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    public IEnumerable<string> BerthViolations(Visit visit, Berth berth, long arrival)
    {
        var inForce = RulesAt(arrival);
        var times = VisitTimes.Of(arrival, visit.Stay, inForce.Transit);
        if (IsTooShort(berth, visit.VesselLength))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (tides.Covers(times.Whole) && berth.Depth + tides.LowestIn(times.Stay) - inForce.BerthClearance < visit.Draught)
        {
            yield return ViolationCodes.BerthDepth;
        }

        var kept = new Period(times.Stay.Start - inForce.Turnaround.Ticks, times.Stay.End + inForce.Turnaround.Ticks);
        if (Array.Exists(stays, other => other.CallId != visit.CallId && other.BerthCode == berth.Code && kept.Overlaps(other.Times.Stay)))
        {
            yield return ViolationCodes.BerthOccupied;
        }
    }

    // A longer ship than the berth is refused before the multiplication, which would overflow for absurd lengths.
    private static bool IsTooShort(Berth berth, decimal vesselLength) =>
        vesselLength > berth.Length || vesselLength * BerthLengthFactor > berth.Length;

    private decimal LowestInTransit(VisitTimes times) => Math.Min(tides.LowestIn(times.Entry), tides.LowestIn(times.Exit));

    private readonly record struct OtherStay(Guid CallId, string BerthCode, VisitTimes Times);
}
