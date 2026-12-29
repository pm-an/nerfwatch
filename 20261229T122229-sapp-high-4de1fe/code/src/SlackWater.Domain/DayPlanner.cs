namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        if (calls.Count == 0)
        {
            return [];
        }

        var harbour = new HarbourModel(state);
        var planCalls = calls
            .OrderBy(call => call.Visit.RequestedArrival)
            .ThenBy(call => call.Visit.CallId)
            .Select(call => PlanCall.For(harbour, call))
            .ToArray();
        var placements = new PlanSearch(planCalls, harbour.Berths.Count).Run();

        return
        [
            .. planCalls.Zip(placements)
                .Where(pair => pair.Second.IsPlaced)
                .Select(pair => Stay(pair.First.Call.Visit, harbour.Berths[pair.Second.Berth], pair.Second.Step)),
        ];
    }

    private static PlannedStay Stay(Visit visit, Berth berth, int step) =>
        new(visit.CallId, berth.Code, visit.RequestedArrival.AddMinutes(step * PlanningGrid.StepMinutes), visit.Stay);
}
