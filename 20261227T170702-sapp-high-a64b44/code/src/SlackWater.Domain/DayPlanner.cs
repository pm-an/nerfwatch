using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var problem = new DayPlanProblem(state, calls);
        if (problem.Calls.Length == 0)
        {
            return [];
        }

        var plan = new DayPlanSearch(problem).Run();
        return
        [
            .. Enumerable.Range(0, problem.Calls.Length).Where(plan.IsPlanned).Select(call => new PlannedStay(
                problem.Calls[call].Visit.CallId,
                problem.Berths[plan.BerthOf(call)].Code,
                new DateTimeOffset(plan.ArrivalOf(call), TimeSpan.Zero),
                problem.Calls[call].Visit.Stay)),
        ];
    }
}
