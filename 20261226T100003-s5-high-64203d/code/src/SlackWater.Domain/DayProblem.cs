namespace SlackWater.Domain;

/// <summary>The day plan in whole steps of delay after each requested arrival.</summary>
internal sealed class DayProblem
{
    public const int StepCount = (48 * 60 / StepMinutes) + 1;
    public const int WordCount = (StepCount + StepMask.WordBits - 1) / StepMask.WordBits;
    public const int LeaveOutSteps = 4320 / StepMinutes;
    private const int StepMinutes = 5;
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(StepMinutes);

    private readonly IReadOnlyList<DayCall> _calls;
    private readonly List<Berth> _berths;

    public DayProblem(HarbourState state, IReadOnlyList<DayCall> calls, IVisitPlanner rules)
    {
        _calls = calls;
        CallCount = calls.Count;
        BerthCount = state.Berths.Count;
        _berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        var origin = calls.Select(call => call.Visit.RequestedArrival).DefaultIfEmpty().Min();
        Priorities = [.. calls.Select(call => call.Priority)];
        RequestSteps = [.. calls.Select(call => (int)((call.Visit.RequestedArrival - origin) / Step))];
        StaySteps = [.. calls.Select(call => (int)(call.Visit.Stay / Step))];

        OpenSteps = new ulong[calls.Count * _berths.Count * WordCount];
        OpenAnywhere = new ulong[calls.Count * WordCount];
        var nearby = state with { Tides = RelevantTides(state, calls) };
        for (var call = 0; call < calls.Count; call++)
        {
            FillOpenSteps(nearby, call, rules);
        }

        var variants = calls.Select(call => CallVariant.For(call.Visit, state.Rules, StepCount, Step).ToList()).ToList();
        FirstVariant = [.. variants.Select((_, index) => variants.Take(index).Sum(own => own.Count))];
        Conflicts = new ConflictTables([.. variants.SelectMany(own => own)], origin, StepCount, Step);
    }

    public readonly int CallCount;

    public readonly int BerthCount;

    public readonly int[] Priorities;

    public readonly int[] RequestSteps;

    public readonly int[] StaySteps;

    /// <summary>Per call and berth, the steps that are valid when no other call is added.</summary>
    public readonly ulong[] OpenSteps;

    /// <summary>Per call, the steps that are open at one berth or more.</summary>
    public readonly ulong[] OpenAnywhere;

    /// <summary>Per call, the first of its variants. They are in order of step.</summary>
    public readonly int[] FirstVariant;

    public readonly ConflictTables Conflicts;

    public PlannedStay ToStay(int call, Placement placement)
    {
        var visit = _calls[call].Visit;
        return new PlannedStay(visit.CallId, _berths[placement.Berth].Code, visit.RequestedArrival + (placement.Step * Step), visit.Stay);
    }

    /// <summary>Checking a visit reads every tide point, so a long tide table would take most of the time.</summary>
    private static List<TidePoint> RelevantTides(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var ordered = state.Tides.OrderBy(point => point.At).ToList();
        if (calls.Count == 0)
        {
            return ordered;
        }

        var transit = state.Rules.Max(rules => rules.Transit);
        var from = calls.Min(call => call.Visit.RequestedArrival) - transit;
        var to = calls.Max(call => call.Visit.RequestedArrival + call.Visit.Stay) + (StepCount * Step) + transit;
        var first = Math.Max(0, ordered.FindLastIndex(point => point.At <= from));
        var last = ordered.FindIndex(point => point.At >= to);
        return ordered[first..(last < 0 ? ordered.Count : last + 1)];
    }

    private void FillOpenSteps(HarbourState state, int call, IVisitPlanner rules)
    {
        var visit = _calls[call].Visit;
        var candidates = Enumerable.Range(0, _berths.Count).ToList();
        for (var step = 0; step < StepCount; step++)
        {
            foreach (var berth in candidates.ToList())
            {
                var violations = rules.Check(state, visit, _berths[berth].Code, visit.RequestedArrival + (step * Step));
                if (violations.Count == 0)
                {
                    StepMask.Add(OpenSteps, ((call * _berths.Count) + berth) * WordCount, step, step);
                    StepMask.Add(OpenAnywhere, call * WordCount, step, step);
                }
                else if (violations.Any(IsForEveryStep))
                {
                    candidates.Remove(berth);
                }
                else if (violations.Any(IsForEveryBerth))
                {
                    break;
                }
            }
        }
    }

    private static bool IsForEveryStep(string code) => code is ViolationCodes.BerthLength or ViolationCodes.BerthPower;

    private static bool IsForEveryBerth(string code) =>
        code is ViolationCodes.TideUnknown or ViolationCodes.ChannelDepth or ViolationCodes.ChannelBusy or ViolationCodes.HarbourClosed;
}
