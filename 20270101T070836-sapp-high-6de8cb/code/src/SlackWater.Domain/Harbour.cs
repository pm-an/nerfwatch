namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many visits against it.</summary>
internal sealed class Harbour
{
    private const decimal LengthMargin = 1.1m;

    private readonly IReadOnlyList<HarbourRules> rules;
    private readonly TideTable tides;
    private readonly Interval[] closures;
    private readonly (PlannedStay Plan, VisitTimes Times)[] planned;

    public Harbour(HarbourState state)
    {
        rules = state.Rules;
        tides = new TideTable(state.Tides);
        closures = [.. state.Closures.Select(closure => new Interval(closure.From, closure.To))];
        planned =
        [
            .. state.PlannedStays.Select(plan =>
                (plan, VisitTimes.Of(plan.Arrival, plan.Stay, RuleBook.InForce(state.Rules, plan.Arrival).Transit))),
        ];
    }

    public Violations Check(Visit visit, Berth berth, DateTimeOffset arrival)
    {
        var inForce = RuleBook.InForce(rules, arrival);
        var times = VisitTimes.Of(arrival, visit.Stay, inForce.Transit);
        return CheckPassage(visit, times, inForce) | CheckBerth(visit, berth, times, inForce);
    }

    /// <summary>The rules that do not depend on the berth: tide, channel and closures.</summary>
    public Violations CheckPassage(Visit visit, VisitTimes times, HarbourRules inForce)
    {
        var found = Violations.None;
        if (!tides.Covers(times.Whole))
        {
            found |= Violations.TideUnknown;
        }
        else if (IsChannelTooShallow(visit, times.Inbound, inForce) || IsChannelTooShallow(visit, times.Outbound, inForce))
        {
            found |= Violations.ChannelDepth;
        }

        foreach (var (plan, other) in planned)
        {
            if (plan.CallId != visit.CallId && (times.TransitOverlaps(other.Inbound) || times.TransitOverlaps(other.Outbound)))
            {
                found |= Violations.ChannelBusy;
            }
        }

        foreach (var closure in closures)
        {
            if (times.TransitOverlaps(closure))
            {
                found |= Violations.HarbourClosed;
            }
        }

        return found;
    }

    public Violations CheckBerth(Visit visit, Berth berth, VisitTimes times, HarbourRules inForce)
    {
        var found = CheckFit(visit, berth);

        // Compared by subtraction so that an absurd draught cannot overflow.
        if (tides.Covers(times.Whole) && berth.Depth + tides.Lowest(times.Stay) - inForce.BerthClearance < visit.Draught)
        {
            found |= Violations.BerthDepth;
        }

        foreach (var (plan, other) in planned)
        {
            if (plan.CallId != visit.CallId
                && plan.BerthCode == berth.Code
                && times.Stay.From < other.Stay.To + inForce.Turnaround
                && other.Stay.From < times.Stay.To + inForce.Turnaround)
            {
                found |= Violations.BerthOccupied;
            }
        }

        return found;
    }

    /// <summary>The rules that hold or fail whatever the time.</summary>
    public static Violations CheckFit(Visit visit, Berth berth)
    {
        var found = visit.VesselLength > berth.Length / LengthMargin ? Violations.BerthLength : Violations.None;
        return visit.NeedsShorePower && !berth.HasShorePower ? found | Violations.BerthPower : found;
    }

    private bool IsChannelTooShallow(Visit visit, Interval transit, HarbourRules inForce) =>
        inForce.ChannelDepth + tides.Lowest(transit) - inForce.UnderKeelClearance < visit.Draught;
}
