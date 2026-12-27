using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var problem = new DayPlanProblem(state, calls);
        return
        [
            .. new DayPlanSearch(problem).Run().Select(placement =>
            {
                var visit = problem.Candidates[placement.Candidate].Visit;
                var arrival = SearchWindow.ToTime(SearchWindow.ArrivalAt(visit, placement.Step));
                return new PlannedStay(visit.CallId, problem.Berths[placement.Berth].Code, arrival, visit.Stay);
            }),
        ];
    }
}
