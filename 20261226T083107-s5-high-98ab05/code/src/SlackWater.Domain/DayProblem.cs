namespace SlackWater.Domain;

/// <summary>A run of arrival steps that share one version of the harbour rules.</summary>
internal readonly record struct RuleSpan(int First, int Last, long Transit, long Turnaround);

/// <param name="Allowed">Per berth, the steps that are valid beside the fixed stays; null when there are none.</param>
internal sealed record Candidate(DayCall Call, long Requested, long Stay, RuleSpan[] Spans, ulong[]?[] Allowed, int Earliest)
{
    public long MissedCost => (long)Call.Priority * DayGrid.MissedSteps;

    public long LowestCost => Earliest < DayGrid.Steps ? (long)Call.Priority * Earliest : MissedCost;
}

internal sealed class DayProblem
{
    private static readonly string[] EveryBerthCodes =
    [
        ViolationCodes.TideUnknown, ViolationCodes.ChannelDepth, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
    ];

    private DayProblem(IReadOnlyList<Berth> berths, Candidate[] candidates)
    {
        Berths = berths;
        Candidates = candidates;
    }

    /// <summary>Shortest first, then by code, the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public Candidate[] Candidates { get; }

    public static DayProblem Create(HarbourState state, IReadOnlyList<DayCall> calls, IVisitPlanner planner)
    {
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToList();
        var rules = state.Rules.OrderBy(version => version.ValidFrom).ToList();
        var candidates = calls.Select(call => CreateCandidate(state, berths, rules, call, planner)).ToArray();
        return new DayProblem(berths, candidates);
    }

    public IReadOnlyList<PlannedStay> ToStays(Schedule schedule)
    {
        var stays = new List<PlannedStay>();
        for (var call = 0; call < Candidates.Length; call++)
        {
            var placement = schedule[call];
            if (placement.IsPlaced)
            {
                var visit = Candidates[call].Call.Visit;
                var arrival = DayGrid.Arrival(visit.RequestedArrival, placement.Step);
                stays.Add(new PlannedStay(visit.CallId, Berths[placement.Berth].Code, arrival, visit.Stay));
            }
        }

        return stays;
    }

    private static Candidate CreateCandidate(
        HarbourState state, List<Berth> berths, List<HarbourRules> rules, DayCall call, IVisitPlanner planner)
    {
        var requested = call.Visit.RequestedArrival.UtcTicks;
        var allowed = AllowedSteps(Around(state, call.Visit), berths, call.Visit, planner);
        var earliest = DayGrid.Steps;
        foreach (var steps in allowed)
        {
            if (steps is not null)
            {
                earliest = Math.Min(earliest, StepSet.First(steps));
            }
        }

        return new Candidate(call, requested, call.Visit.Stay.Ticks, Spans(rules, requested), allowed, earliest);
    }

    // Every check reads all it is given, so a long tide table or history would use up the time limit.
    private static HarbourState Around(HarbourState state, Visit visit)
    {
        var transit = state.Rules.Max(version => version.Transit);
        var reach = transit + transit + state.Rules.Max(version => version.Turnaround);
        var from = visit.RequestedArrival - reach;
        var to = DayGrid.Arrival(visit.RequestedArrival, DayGrid.Steps - 1) + visit.Stay + reach;
        var tides = state.Tides.OrderBy(point => point.At).ToList();
        var first = Math.Max(0, tides.FindLastIndex(point => point.At <= from));
        var last = tides.FindIndex(point => point.At >= to);
        var stays = state.PlannedStays.Where(stay => stay.Arrival < to && stay.Arrival + stay.Stay > from);
        return state with
        {
            Tides = tides.GetRange(first, (last < 0 ? tides.Count : last + 1) - first),
            PlannedStays = [.. stays],
        };
    }

    private static ulong[]?[] AllowedSteps(HarbourState state, List<Berth> berths, Visit visit, IVisitPlanner planner)
    {
        var allowed = new ulong[]?[berths.Count];
        var closedToAll = new bool[DayGrid.Steps];
        for (var berth = 0; berth < berths.Count; berth++)
        {
            for (var step = 0; step < DayGrid.Steps; step++)
            {
                if (closedToAll[step])
                {
                    continue;
                }

                var broken = planner.Check(state, visit, berths[berth].Code, DayGrid.Arrival(visit.RequestedArrival, step));
                if (broken.Count == 0)
                {
                    StepSet.Add(allowed[berth] ??= new ulong[DayGrid.Words], 0, step, step);
                }
                else if (broken.Contains(ViolationCodes.BerthLength) || broken.Contains(ViolationCodes.BerthPower))
                {
                    break;
                }
                else
                {
                    closedToAll[step] = broken.Any(EveryBerthCodes.Contains);
                }
            }
        }

        return allowed;
    }

    private static RuleSpan[] Spans(List<HarbourRules> rules, long requested)
    {
        var spans = new List<RuleSpan>();
        for (var version = 0; version < rules.Count; version++)
        {
            var first = FirstStepFrom(rules[version].ValidFrom.UtcTicks, requested);
            var last = version + 1 < rules.Count
                ? FirstStepFrom(rules[version + 1].ValidFrom.UtcTicks, requested) - 1
                : DayGrid.Steps - 1;
            if (first <= last)
            {
                spans.Add(new RuleSpan(first, last, rules[version].Transit.Ticks, rules[version].Turnaround.Ticks));
            }
        }

        return [.. spans];
    }

    private static int FirstStepFrom(long moment, long requested) =>
        (int)Math.Clamp(StepSet.FloorDivide(moment - requested - 1, DayGrid.StepTicks) + 1, 0, DayGrid.Steps);
}
