namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var tides = new TideTable(state.Tides);
        var options = calls
            .Select(call => new DayPlanOptions(state, tides, call))
            .Where(call => call.Arrivals.Length > 0)
            .ToArray();
        var plan = new DayPlanSearch(options, state.Berths.Count).Run();
        return
        [
            .. Enumerable.Range(0, options.Length)
                .Where(plan.IsPlaced)
                .Select(call => new PlannedStay(
                    options[call].CallId,
                    state.Berths[plan.BerthOf(call)].Code,
                    new DateTimeOffset(plan.ArrivalOf(call), TimeSpan.Zero),
                    options[call].Stay)),
        ];
    }
}
