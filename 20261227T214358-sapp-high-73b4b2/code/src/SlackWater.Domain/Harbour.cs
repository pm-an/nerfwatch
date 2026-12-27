namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many visits against it.</summary>
internal sealed class Harbour
{
    private const decimal LengthFactor = 1.1m;

    private readonly TideCurve tides;
    private readonly Closure[] closures;
    private readonly (PlannedStay Stay, VisitTimes Times)[] planned;

    public Harbour(HarbourState state)
    {
        tides = new TideCurve(state.Tides);
        Rules = new RuleBook(state.Rules);
        closures = [.. state.Closures];
        planned = [.. state.PlannedStays.Select(stay => (stay, VisitTimes.Of(stay.Arrival, stay.Stay, Rules.At(stay.Arrival).Transit)))];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>Shortest first, then by code: the order in which berths are preferred.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public RuleBook Rules { get; }

    public List<string> Check(Visit visit, Berth berth, DateTimeOffset arrival)
    {
        var rules = Rules.At(arrival);
        var times = VisitTimes.Of(arrival, visit.Stay, rules.Transit);
        var tideKnown = IsTideKnown(times);
        var broken = new List<string>();

        void Require(bool holds, string code)
        {
            if (!holds)
            {
                broken.Add(code);
            }
        }

        Require(tideKnown, ViolationCodes.TideUnknown);
        Require(IsLongEnough(berth, visit), ViolationCodes.BerthLength);
        Require(HasPower(berth, visit), ViolationCodes.BerthPower);
        Require(!tideKnown || IsChannelDeepEnough(visit, times, rules), ViolationCodes.ChannelDepth);
        Require(!tideKnown || IsBerthDeepEnough(berth, visit, times, rules), ViolationCodes.BerthDepth);
        Require(IsBerthFree(berth, visit, times, rules), ViolationCodes.BerthOccupied);
        Require(IsChannelFree(visit, times), ViolationCodes.ChannelBusy);
        Require(IsOpen(times), ViolationCodes.HarbourClosed);
        return broken;
    }

    /// <summary>Whether the berth could ever take the ship, whatever the time.</summary>
    public static bool Fits(Berth berth, Visit visit) => IsLongEnough(berth, visit) && HasPower(berth, visit);

    /// <summary>Whether the ship can come and go at these times, whichever berth it takes.</summary>
    public bool CanPass(Visit visit, VisitTimes times, HarbourRules rules) =>
        IsTideKnown(times) && IsChannelDeepEnough(visit, times, rules) && IsChannelFree(visit, times) && IsOpen(times);

    /// <summary>Whether a berth that fits can hold the ship at these times. Needs a known tide.</summary>
    public bool CanStay(Berth berth, Visit visit, VisitTimes times, HarbourRules rules) =>
        IsBerthDeepEnough(berth, visit, times, rules) && IsBerthFree(berth, visit, times, rules);

    private bool IsTideKnown(VisitTimes times) => tides.Covers(times.Inbound.Start, times.Outbound.End);

    // The first comparison keeps an absurd length from overflowing the multiplication.
    private static bool IsLongEnough(Berth berth, Visit visit) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * LengthFactor <= berth.Length;

    private static bool HasPower(Berth berth, Visit visit) => !visit.NeedsShorePower || berth.HasShorePower;

    // Depths are compared with the draught on one side so that an absurd draught cannot overflow.
    private bool IsChannelDeepEnough(Visit visit, VisitTimes times, HarbourRules rules)
    {
        var margin = rules.ChannelDepth - rules.UnderKeelClearance;
        return tides.Lowest(times.Inbound) + margin >= visit.Draught && tides.Lowest(times.Outbound) + margin >= visit.Draught;
    }

    private bool IsBerthDeepEnough(Berth berth, Visit visit, VisitTimes times, HarbourRules rules) =>
        tides.Lowest(times.Stay) + berth.Depth - rules.BerthClearance >= visit.Draught;

    private bool IsBerthFree(Berth berth, Visit visit, VisitTimes times, HarbourRules rules)
    {
        foreach (var (other, otherTimes) in planned)
        {
            if (other.CallId != visit.CallId
                && other.BerthCode == berth.Code
                && times.Stay.Start < Instants.Add(otherTimes.Stay.End, rules.Turnaround)
                && otherTimes.Stay.Start < Instants.Add(times.Stay.End, rules.Turnaround))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsChannelFree(Visit visit, VisitTimes times)
    {
        foreach (var (other, otherTimes) in planned)
        {
            if (other.CallId != visit.CallId && times.TransitsOverlap(otherTimes))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsOpen(VisitTimes times)
    {
        foreach (var closure in closures)
        {
            if (times.TransitsOverlap(new Interval(closure.From, closure.To)))
            {
                return false;
            }
        }

        return true;
    }
}
