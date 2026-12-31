namespace SlackWater.Domain;

/// <summary>The rules of the harbour, split in those that depend on the time only and those that depend on the berth.</summary>
internal sealed class HarbourChecks
{
    private const decimal BerthLengthFactor = 1.1m;

    private readonly TideCurve tide;
    private readonly RuleBook ruleBook;
    private readonly Period[] closures;
    private readonly (PlannedStay Stay, Passage Passage)[] planned;

    public HarbourChecks(HarbourState state)
    {
        tide = new TideCurve(state.Tides);
        ruleBook = new RuleBook(state.Rules);
        closures = [.. state.Closures.Select(closure => new Period(closure.From, closure.To))];
        planned = [.. state.PlannedStays.Select(stay => (stay, ruleBook.PassageOf(stay)))];
    }

    public Passage PassageOf(Visit visit, DateTimeOffset arrival) =>
        Passage.Of(ruleBook.At(arrival), arrival, visit.Stay).WithTide(tide);

    public IEnumerable<string> BrokenByTime(Visit visit, Passage passage)
    {
        if (passage.LowestInChannel is not { } lowest)
        {
            yield return ViolationCodes.TideUnknown;
        }
        else if (IsTooShallow(passage.Rules.ChannelDepth + lowest, passage.Rules.UnderKeelClearance, visit))
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (Array.Exists(planned, other => other.Stay.CallId != visit.CallId && passage.SharesChannelWith(other.Passage)))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (Array.Exists(closures, passage.TransitOverlaps))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    public IEnumerable<string> BrokenByBerth(Visit visit, Passage passage, Berth berth)
    {
        if (IsTooShort(berth, visit))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        if (passage.LowestAtBerth is { } lowest && IsTooShallow(berth.Depth + lowest, passage.Rules.BerthClearance, visit))
        {
            yield return ViolationCodes.BerthDepth;
        }

        var claimed = passage.Alongside.Widen(passage.Rules.Turnaround);
        if (Array.Exists(planned, other => IsOtherAt(other.Stay, visit, berth) && claimed.Overlaps(other.Passage.Alongside)))
        {
            yield return ViolationCodes.BerthOccupied;
        }
    }

    private static bool IsOtherAt(PlannedStay stay, Visit visit, Berth berth) =>
        stay.CallId != visit.CallId && stay.BerthCode == berth.Code;

    // The plain comparison comes first because the product of an absurd length does not fit in a decimal.
    private static bool IsTooShort(Berth berth, Visit visit) =>
        berth.Length < visit.VesselLength || berth.Length < visit.VesselLength * BerthLengthFactor;

    // Subtracting the clearance, instead of adding it to the draught, keeps an absurd draught within a decimal.
    private static bool IsTooShallow(decimal water, decimal clearance, Visit visit) => water - clearance < visit.Draught;
}
