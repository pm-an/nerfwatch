namespace SlackWater.Domain;

/// <summary>The rules for one visit at one arrival, at any berth.</summary>
internal sealed class VisitCheck
{
    private const decimal LengthMargin = 1.1m;

    private readonly Harbour harbour;
    private readonly Visit visit;
    private readonly VisitTimes times;
    private readonly bool tideKnown;
    private readonly bool channelDeepEnough;
    private readonly bool channelBusy;
    private readonly bool harbourClosed;
    private readonly decimal lowestAtBerth;

    public VisitCheck(Harbour harbour, Visit visit, DateTimeOffset arrival, HarbourRules rules)
    {
        this.harbour = harbour;
        this.visit = visit;
        Rules = rules;
        times = VisitTimes.For(arrival, visit.Stay, rules);
        tideKnown = harbour.Tide.Covers(times.Whole);
        if (tideKnown)
        {
            var lowestInChannel = Math.Min(harbour.Tide.LowestIn(times.Inbound), harbour.Tide.LowestIn(times.Outbound));
            channelDeepEnough = rules.ChannelDepth + lowestInChannel - rules.UnderKeelClearance >= visit.Draught;
            lowestAtBerth = harbour.Tide.LowestIn(times.Berthed);
        }

        channelBusy = harbour.OtherStays(visit.CallId)
            .Any(other => times.TransitOverlaps(other.Times.Inbound) || times.TransitOverlaps(other.Times.Outbound));
        harbourClosed = harbour.Closures.Any(closure => times.TransitOverlaps(new Period(closure.From, closure.To)));
    }

    public HarbourRules Rules { get; }

    /// <summary>False when no berth can make this arrival valid.</summary>
    public bool ChannelOpen => tideKnown && channelDeepEnough && !channelBusy && !harbourClosed;

    public bool Allows(Berth berth) => ChannelOpen && !Violations(berth).Any();

    public IEnumerable<string> Violations(Berth berth)
    {
        if (!tideKnown)
        {
            yield return ViolationCodes.TideUnknown;
        }

        if (visit.VesselLength > berth.Length || visit.VesselLength * LengthMargin > berth.Length)
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (tideKnown && !channelDeepEnough)
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (tideKnown && berth.Depth + lowestAtBerth - Rules.BerthClearance < visit.Draught)
        {
            yield return ViolationCodes.BerthDepth;
        }

        if (IsOccupied(berth))
        {
            yield return ViolationCodes.BerthOccupied;
        }

        if (channelBusy)
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (harbourClosed)
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    private bool IsOccupied(Berth berth) =>
        harbour.OtherStays(visit.CallId).Any(other =>
            other.Stay.BerthCode == berth.Code
            && other.Times.Berthed.From < times.Berthed.To.Shift(Rules.Turnaround)
            && times.Berthed.From < other.Times.Berthed.To.Shift(Rules.Turnaround));
}
