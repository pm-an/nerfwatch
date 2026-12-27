namespace SlackWater.Domain;

/// <summary>Where a call could go if it were the only one to add. Worked out once, so that the search only looks at the added calls.</summary>
internal sealed class CallOptions
{
    private const int Never = ArrivalSteps.Count;

    private readonly int[] _nextOpenStep;
    private readonly int[][] _nextOpenStepAtBerth;
    private readonly HarbourRules[] _rules;
    private readonly int[] _nextRulesStep;

    public CallOptions(Harbour harbour, IReadOnlyList<Berth> berths, DayCall call)
    {
        Call = call;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        var neighbours = harbour.NeighboursOf(call.Visit.CallId);
        ArrivalCheck[] checks = [.. ArrivalSteps.From(call.Visit.RequestedArrival).Select(arrival => harbour.Check(call.Visit, neighbours, arrival))];
        _rules = [.. ArrivalSteps.From(call.Visit.RequestedArrival).Select(harbour.RulesAt)];
        _nextRulesStep = NextSteps(step => step > 0 && step < _rules.Length && _rules[step] != _rules[step - 1]);
        _nextOpenStepAtBerth = [.. berths.Select(berth => NextSteps(step => step < checks.Length && checks[step].Allows(berth)))];
        _nextOpenStep = NextSteps(step => _nextOpenStepAtBerth.Any(steps => steps[step] == step));
    }

    public DayCall Call { get; }

    public long Requested { get; }

    public long Stay { get; }

    public bool HasOptions => _nextOpenStep[0] != Never;

    /// <summary>The first step from the given one at which any berth is open to this call, or the step count when there is none.</summary>
    public int NextOpenStep(int step) => step < Never ? _nextOpenStep[step] : Never;

    /// <summary>The first step from the given one at which the berth is open to this call, or the step count when there is none.</summary>
    public int NextOpenStep(int berth, int step) => _nextOpenStepAtBerth[berth][step];

    public long Transit(int step) => _rules[step].Transit.Ticks;

    public long Turnaround(int step) => _rules[step].Turnaround.Ticks;

    public long ArrivalAt(int step) => Requested + (step * ArrivalSteps.Length.Ticks);

    /// <summary>The first step that can be free when the given one is blocked until a moment. Other rules may free the way sooner.</summary>
    public int StepAfter(int step, long freeFrom)
    {
        var sinceRequest = freeFrom - Requested + ArrivalSteps.Length.Ticks - 1;
        return (int)Math.Min(_nextRulesStep[step + 1], sinceRequest / ArrivalSteps.Length.Ticks);
    }

    public int CostAt(int step) => DayPlanCost.Planned(Call.Priority, step * ArrivalSteps.Length);

    private static int[] NextSteps(Func<int, bool> matches)
    {
        var next = new int[Never + 1];
        next[Never] = Never;
        for (var step = Never - 1; step >= 0; step--)
        {
            next[step] = matches(step) ? step : next[step + 1];
        }

        return next;
    }
}
