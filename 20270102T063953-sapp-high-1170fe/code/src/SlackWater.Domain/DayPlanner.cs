using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var problem = new DayProblem(state, calls);
        var placements = new DaySearch(problem).FindBest();
        return [.. problem.Visits.Zip(placements).Where(pair => !pair.Second.IsNone).Select(pair => problem.ToStay(pair.First, pair.Second))];
    }
}
