namespace SlackWater.Domain;

/// <summary>The lowest tide during the transits and during the stay.</summary>
internal sealed record VisitTides(decimal Transits, decimal Stay);

/// <summary>The rules for one visit at one arrival. What does not depend on the berth is worked out once.</summary>
internal sealed class ArrivalCheck(Harbour harbour, Visit visit, HarbourRules rules, VisitTimes times, VisitTides? tides)
{
    private const decimal BerthLengthPerVesselLength = 1.1m;

    private readonly bool isChannelTooShallow =
        tides is not null && rules.ChannelDepth + tides.Transits - rules.UnderKeelClearance < visit.Draught;

    private readonly bool isChannelBusy = harbour.IsChannelBusy(visit.CallId, times);
    private readonly bool isClosed = harbour.IsClosedFor(times);

    public bool CanPass => tides is not null && !isChannelTooShallow && !isChannelBusy && !isClosed;

    public bool Fits(Berth berth) => CanPass && !Violations(berth).Any();

    public IEnumerable<string> Violations(Berth berth)
    {
        if (tides is null)
        {
            yield return ViolationCodes.TideUnknown;
        }

        if (IsTooShort(berth))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (isChannelTooShallow)
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (tides is not null && berth.Depth + tides.Stay - rules.BerthClearance < visit.Draught)
        {
            yield return ViolationCodes.BerthDepth;
        }

        if (harbour.IsOccupied(visit.CallId, berth.Code, times.Stay, rules.Turnaround))
        {
            yield return ViolationCodes.BerthOccupied;
        }

        if (isChannelBusy)
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (isClosed)
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    // The plain comparison comes first because the product overflows for absurd vessel lengths.
    private bool IsTooShort(Berth berth) =>
        visit.VesselLength > berth.Length || visit.VesselLength * BerthLengthPerVesselLength > berth.Length;
}
