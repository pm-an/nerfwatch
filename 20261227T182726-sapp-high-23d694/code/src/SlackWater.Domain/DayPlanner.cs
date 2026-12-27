namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var meter = new WorkMeter();
        return new DayPlanSearch(new DayPlanProblem(new Harbour(state), calls, meter), meter).Run();
    }
}
