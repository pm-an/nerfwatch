using SlackWater.Domain.DayPlanning;
using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        var berths = BerthPreference.InOrder(state.Berths);
        var options = calls.Select(call => new CallOptions(harbour, berths, call)).Where(call => call.FirstOpenStep < PlanningGrid.StepCount).ToArray();
        var plan = new DayPlanSearch(options, berths.Length).Run();
        return
        [
            .. Enumerable.Range(0, options.Length)
                .Where(plan.IsPlaced)
                .Select(call => new PlannedStay(
                    options[call].Visit.CallId,
                    berths[plan.BerthOf(call)].Code,
                    new DateTimeOffset(options[call].ArrivalAt(plan.StepOf(call)), TimeSpan.Zero),
                    options[call].Visit.Stay)),
        ];
    }
}
