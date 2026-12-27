using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var problem = new DayPlanProblem(state, calls);
        return [.. new DayPlanSearch(problem).Run().Select(place =>
        {
            var visit = calls[place.Option.Source.Call].Visit;
            var arrival = new DateTimeOffset(ArrivalWindow.ArrivalAt(visit, place.Step), TimeSpan.Zero);
            return new PlannedStay(visit.CallId, problem.Berths[place.Berth].Code, arrival, visit.Stay);
        })];
    }
}
