namespace SlackWater.Domain;

/// <summary>Asks the visit planner which berths and arrivals a call can have next to the fixed stays.</summary>
internal sealed class CallOptionsReader
{
    private static readonly string[] BerthNeverFits = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];
    private static readonly string[] OtherBerthMayFit = [ViolationCodes.BerthDepth, ViolationCodes.BerthOccupied];

    private readonly VisitPlanner _visitPlanner;
    private readonly HarbourState _state;
    private readonly List<Berth> _berths;
    private readonly DateTimeOffset _origin;
    private readonly TimeSpan _longestTransit;

    public CallOptionsReader(VisitPlanner visitPlanner, HarbourState state, List<Berth> berths, DateTimeOffset firstRequest)
    {
        _visitPlanner = visitPlanner;
        _state = state with { Tides = [.. state.Tides.OrderBy(point => point.At)] };
        _berths = berths;
        _longestTransit = state.Rules.Max(rules => rules.Transit);
        _origin = firstRequest - _longestTransit - TimeSpan.FromMinutes(1);
    }

    public long Checks { get; private set; }

    public CallOptions Read(DayCall call)
    {
        var visit = call.Visit;
        var rules = Enumerable.Range(0, CallOptions.StepCount).Select(step => RulesAt(CallOptions.ArrivalAt(visit, step))).ToList();
        var nextOnBerth = NextOnBerth(visit);
        var arrival = visit.RequestedArrival - _origin;
        return new CallOptions(call)
        {
            NextOnBerth = nextOnBerth,
            Next = [.. Enumerable.Range(0, CallOptions.StepCount + 1).Select(step => nextOnBerth.Min(next => next[step]))],
            Transit = [.. rules.Select(version => Math.Max(1, RoundUp(version.Transit)))],
            Turnaround = [.. rules.Select(version => RoundUp(version.Turnaround))],
            Arrival = RoundDown(arrival),
            ArrivalRoundedUp = RoundUp(arrival),
            Departure = RoundDown(arrival + visit.Stay),
            DepartureRoundedUp = RoundUp(arrival + visit.Stay),
        };
    }

    private int[][] NextOnBerth(Visit visit)
    {
        var state = _state with { Tides = TidesAround(visit) };
        var candidates = Enumerable.Range(0, _berths.Count)
            .Where(berth => !Check(state, visit, berth, 0).Any(BerthNeverFits.Contains))
            .ToList();
        var next = _berths.Select(_ => new int[CallOptions.StepCount + 1]).ToArray();
        Array.ForEach(next, steps => steps[CallOptions.StepCount] = CallOptions.StepCount);
        for (var step = CallOptions.StepCount - 1; step >= 0; step--)
        {
            var fitting = FittingBerths(state, visit, candidates, step);
            for (var berth = 0; berth < next.Length; berth++)
            {
                next[berth][step] = fitting.Contains(berth) ? step : next[berth][step + 1];
            }
        }

        return next;
    }

    private List<int> FittingBerths(HarbourState state, Visit visit, List<int> candidates, int step)
    {
        var fitting = new List<int>(candidates.Count);
        foreach (var berth in candidates)
        {
            var violations = Check(state, visit, berth, step);
            if (violations.Count == 0)
            {
                fitting.Add(berth);
            }
            else if (violations.Except(OtherBerthMayFit).Any())
            {
                break;
            }
        }

        return fitting;
    }

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, int berth, int step)
    {
        Checks++;
        return _visitPlanner.Check(state, visit, _berths[berth].Code, CallOptions.ArrivalAt(visit, step));
    }

    // The cost of a check grows with the number of tide points, so it only gets the ones this visit can meet.
    private List<TidePoint> TidesAround(Visit visit)
    {
        var from = visit.RequestedArrival - _longestTransit;
        var to = CallOptions.ArrivalAt(visit, CallOptions.StepCount) + visit.Stay + _longestTransit;
        var tides = _state.Tides;
        return [.. tides.Where((point, index) =>
            (index == tides.Count - 1 || tides[index + 1].At > from) && (index == 0 || tides[index - 1].At < to))];
    }

    private HarbourRules RulesAt(DateTimeOffset at) =>
        _state.Rules.Where(rules => rules.ValidFrom <= at).MaxBy(rules => rules.ValidFrom)
            ?? throw new InvalidOperationException($"No harbour rules are valid at {at:O}.");

    private static int RoundDown(TimeSpan time) => (int)Math.Floor(time.TotalMinutes);

    private static int RoundUp(TimeSpan time) => (int)Math.Ceiling(time.TotalMinutes);
}
