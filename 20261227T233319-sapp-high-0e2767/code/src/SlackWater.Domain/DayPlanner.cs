namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    // The search stops after a fixed amount of work instead of a time, so that the same input gives the same plan.
    // On one core this takes a few seconds, well within the 10 seconds that a plan may take.
    private const long MostEffort = 75_000_000;

    // A few calls need far less, and nobody should wait for a search that has nothing left to find.
    private const long MostEffortPerCall = 4_000_000;

    // More calls than this at once make the search slow without making the plan better.
    private const int LargestGroup = 100;

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        var effortPerCall = Math.Min(MostEffortPerCall, MostEffort / Math.Max(calls.Count, 1));
        foreach (var group in Group(calls))
        {
            var harbour = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
            stays.AddRange(PlanGroup(harbour, group, effortPerCall * group.Count));
        }

        return stays;
    }

    /// <summary>Splits the calls where so much time lies between two requests that planning them together gains nothing.</summary>
    private static List<List<DayCall>> Group(IReadOnlyList<DayCall> calls)
    {
        var groups = new List<List<DayCall>>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            if (groups.Count == 0
                || groups[^1].Count == LargestGroup
                || call.Visit.RequestedArrival > ArrivalGrid.Arrival(groups[^1][^1].Visit, ArrivalGrid.Count))
            {
                groups.Add([]);
            }

            groups[^1].Add(call);
        }

        return groups;
    }

    private static IEnumerable<PlannedStay> PlanGroup(HarbourState state, List<DayCall> calls, long effort)
    {
        var model = new DayPlanModel(state, calls);
        var placements = new DayPlanSearch(model).Run(effort);
        return placements.Where(placement => placement.Variant is not null).Select(placement =>
        {
            var visit = calls[placement.Variant!.Call].Visit;
            var berth = model.Berths[placement.Berth];
            return new PlannedStay(visit.CallId, berth.Code, ArrivalGrid.Arrival(visit, placement.Step), visit.Stay);
        });
    }
}
