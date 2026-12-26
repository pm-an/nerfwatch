namespace SlackWater.Domain;

/// <summary>Finds the slots each waiting call could take beside the fixed stays.</summary>
internal sealed class CandidateFinder(HarbourState state, IReadOnlyList<DayCall> calls)
{
    private const int StepCount = 577;
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    private static readonly string[] BerthMismatch = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];

    private readonly VisitPlanner _planner = new();
    private readonly List<HarbourRules> _rules = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];

    public List<CandidateCall> Find() =>
        [.. calls.Select(FindSlots).Where(call => call.Steps.Length > 0)];

    /// <summary>The number of whole steps from zero that lie before the given time.</summary>
    public static int StepsBefore(TimeSpan time) =>
        (int)Math.Clamp((time.Ticks + Step.Ticks - 1) / Step.Ticks, 0, StepCount);

    private CandidateCall FindSlots(DayCall call)
    {
        var visit = call.Visit;
        var nearby = state with { Tides = TidesDuring(visit) };
        var free = state.Berths.Select(_ => new bool[StepCount]).ToArray();
        var suitable = Enumerable.Range(0, state.Berths.Count)
            .Where(berth => !Check(nearby, visit, berth, 0).Intersect(BerthMismatch).Any())
            .OrderByDescending(berth => state.Berths[berth].Depth)
            .ToList();
        for (var step = 0; step < StepCount; step++)
        {
            foreach (var berth in suitable)
            {
                var violations = Check(nearby, visit, berth, step);
                free[berth][step] = violations.Count == 0;

                // Every other violation also holds at the remaining berths, which are no deeper.
                if (violations.Any(code => code != ViolationCodes.BerthOccupied))
                {
                    break;
                }
            }
        }

        return new CandidateCall(call, RulesPeriods(visit), free);
    }

    private IReadOnlyList<string> Check(HarbourState nearby, Visit visit, int berth, int step) =>
        _planner.Check(nearby, visit, state.Berths[berth].Code, visit.RequestedArrival + (step * Step));

    /// <summary>The planner sorts the tide points on every check, so it gets no more than the visit can touch.</summary>
    private List<TidePoint> TidesDuring(Visit visit)
    {
        var transit = _rules.Max(rules => rules.Transit);
        var from = visit.RequestedArrival - transit;
        var to = visit.RequestedArrival + (StepCount * Step) + visit.Stay + transit;
        var ordered = state.Tides.OrderBy(point => point.At).ToList();
        var first = Math.Max(0, ordered.FindLastIndex(point => point.At <= from));
        var last = ordered.FindIndex(point => point.At >= to);
        return ordered[first..(last < 0 ? ordered.Count : last + 1)];
    }

    private List<RulesPeriod> RulesPeriods(Visit visit)
    {
        var starts = _rules.ConvertAll(rules => StepsBefore(rules.ValidFrom - visit.RequestedArrival));
        return [.. _rules
            .Select((rules, index) => new RulesPeriod(starts[index], index + 1 < starts.Count ? starts[index + 1] : StepCount, rules))
            .Where(period => period.FirstStep < period.EndStep)];
    }
}
