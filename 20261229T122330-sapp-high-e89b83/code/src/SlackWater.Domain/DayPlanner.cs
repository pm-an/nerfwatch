namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls) =>
        calls.Count == 0 ? [] : new DayPlanSearch(new DayPlanProblem(state, calls)).Run().ToStays();
}
