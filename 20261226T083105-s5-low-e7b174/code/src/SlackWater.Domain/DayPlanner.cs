namespace SlackWater.Domain;

/// <summary>Plans all waiting calls together, looking for the lowest total of priority times waiting time.</summary>
public sealed class DayPlanner : IDayPlanner
{
    /// <summary>Counted work instead of a clock keeps the plan repeatable. This much takes about six seconds in a Debug build.</summary>
    private const long WorkBudget = 50_000_000;
    private const int Seed = 20270301;

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var fixedCalls = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var options = calls
            .Where(call => !fixedCalls.Contains(call.Visit.CallId))
            .DistinctBy(call => call.Visit.CallId)
            .Select(call => new CallOptions(state, call))
            .Where(call => call.EarliestStep < CallOptions.StepCount)
            .ToArray();
        if (options.Length == 0)
        {
            return [];
        }

        var steps = new DayPlanSearch(options, state.Berths.Count, Seed).Run(WorkBudget);
        return [.. options
            .Select((call, index) => (call, placement: steps[index]))
            .Where(planned => planned.placement.IsPlanned)
            .Select(planned => planned.call.ToStay(state.Berths[planned.placement.Berth].Code, planned.placement.Step))];
    }
}
