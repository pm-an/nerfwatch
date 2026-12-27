namespace SlackWater.Domain.DayPlanning;

/// <summary>What a day plan starts from: where each call may go around everything that is fixed, and what waiting costs.</summary>
internal sealed class DayPlanProblem
{
    private readonly HarbourWatch watch;
    private readonly IReadOnlyList<DayCall> calls;

    public DayPlanProblem(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        this.calls = calls;
        watch = new HarbourWatch(state);
        Berths = [.. ArrivalWindow.InOrderOfChoice(state.Berths)];
        Options = [.. calls.SelectMany((_, call) => OptionsOf(call))];
    }

    public Berth[] Berths { get; }

    public int CallCount => calls.Count;

    /// <summary>In order of call, then of time: the steps under a later version of the rules come last.</summary>
    public DayOption[] Options { get; }

    public int CostPerStep(int call) => calls[call].Priority * (int)ArrivalWindow.Step.TotalMinutes;

    public int CostLeftOut(int call) => calls[call].Priority * DayPlanCost.LeftOutMinutes;

    private IEnumerable<DayOption> OptionsOf(int call)
    {
        var visit = calls[call].Visit;
        var suitable = Enumerable.Range(0, Berths.Length)
            .Where(berth => HarbourWatch.IsLongEnough(Berths[berth], visit) && HarbourWatch.HasPowerFor(Berths[berth], visit))
            .ToArray();
        var options = new Dictionary<HarbourRules, DayOption>(ReferenceEqualityComparer.Instance);
        for (var step = 0; step < ArrivalWindow.Steps; step++)
        {
            var arrival = ArrivalWindow.ArrivalAt(visit, step);
            var inForce = watch.RulesAt(arrival);
            foreach (var berth in OpenBerths(visit, arrival, inForce, suitable))
            {
                if (!options.TryGetValue(inForce, out var option))
                {
                    option = new DayOption(call, visit, inForce, Berths.Length);
                    options.Add(inForce, option);
                }

                option.Add(berth, step);
            }
        }

        return options.Values.OrderBy(option => option.Rules.ValidFrom);
    }

    private IEnumerable<int> OpenBerths(Visit visit, long arrival, HarbourRules inForce, int[] suitable)
    {
        var times = watch.TimesOf(visit.Stay, arrival);
        if (!watch.IsTideKnown(times) || !watch.IsChannelDeepEnough(visit, times, inForce)
            || !watch.IsOpen(times) || !watch.IsChannelFree(visit.CallId, times))
        {
            return [];
        }

        var lowest = watch.LowestDuringStay(times);
        return suitable.Where(berth => HarbourWatch.IsBerthDeepEnough(Berths[berth], visit, lowest, inForce)
            && watch.IsBerthFree(Berths[berth].Code, visit.CallId, times, inForce));
    }
}
