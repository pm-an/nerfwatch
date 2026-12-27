namespace SlackWater.Domain;

/// <summary>One harbour state, prepared to judge many arrivals of the same visit.</summary>
internal sealed class HarbourBook
{
    /// <summary>A berth is at least this many times as long as the vessel.</summary>
    private const decimal LengthMargin = 1.1m;

    private readonly TideTable tides;
    private readonly Visit visit;
    private readonly IReadOnlyList<HarbourRules> rules;
    private readonly Period[] closures;
    private readonly (string BerthCode, Passage Passage)[] others;

    public HarbourBook(HarbourState state, TideTable tides, Visit visit)
    {
        this.tides = tides;
        this.visit = visit;
        rules = state.Rules;
        closures = [.. state.Closures.Select(closure => Period.Between(closure.From, closure.To))];
        others =
        [
            .. state.PlannedStays
                .Where(stay => stay.CallId != visit.CallId)
                .Select(stay => (stay.BerthCode, Passage.Of(state.Rules, stay.Arrival, stay.Stay))),
        ];
    }

    public Passage PassageAt(DateTimeOffset arrival) => Passage.Of(rules, arrival, visit.Stay);

    /// <summary>Broken rules that do not depend on the berth.</summary>
    public IEnumerable<string> ChannelViolations(Passage passage)
    {
        if (!tides.Covers(passage.Whole))
        {
            yield return ViolationCodes.TideUnknown;
        }
        else if (LowestInChannel(passage) + passage.Rules.ChannelDepth - passage.Rules.UnderKeelClearance < visit.Draught)
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (Array.Exists(others, other => other.Passage.SharesChannelWith(passage)))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (Array.Exists(closures, passage.UsesChannelDuring))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    /// <summary>Broken rules of one berth.</summary>
    public IEnumerable<string> BerthViolations(Passage passage, Berth berth)
    {
        if (!IsLongEnough(berth))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (tides.Covers(passage.Whole)
            && berth.Depth + tides.LowestDuring(passage.Stay) - passage.Rules.BerthClearance < visit.Draught)
        {
            yield return ViolationCodes.BerthDepth;
        }

        var turnaround = passage.Rules.Turnaround.Ticks;
        var needed = new Period(passage.Stay.From - turnaround, passage.Stay.To + turnaround);
        if (Array.Exists(others, other => other.BerthCode == berth.Code && other.Passage.Stay.Overlaps(needed)))
        {
            yield return ViolationCodes.BerthOccupied;
        }
    }

    // The first comparison also keeps the product within the range of a decimal.
    private bool IsLongEnough(Berth berth) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * LengthMargin <= berth.Length;

    private decimal LowestInChannel(Passage passage) =>
        Math.Min(tides.LowestDuring(passage.Inbound), tides.LowestDuring(passage.Outbound));
}
