namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    // The tables of a problem grow with the square of its calls, so a harbour with a very long list is planned in parts.
    private const int CallsPerPart = 60;

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var parts = calls
            .OrderByDescending(call => call.Priority)
            .ThenBy(call => call.Visit.RequestedArrival)
            .Chunk(CallsPerPart)
            .ToArray();
        var harbour = state with { Berths = state.BerthsByPreference() };
        var added = new List<PlannedStay>();
        foreach (var part in parts)
        {
            var problem = new DayPlanProblem(harbour.WithStays(added), part);
            var draft = new DayPlanSearch(problem, parts.Length).Run();
            added.AddRange(StaysOf(draft, part, harbour.Berths));
        }

        return added;
    }

    private static IEnumerable<PlannedStay> StaysOf(DayPlanDraft draft, DayCall[] calls, IReadOnlyList<Berth> berths) =>
        from index in Enumerable.Range(0, calls.Length)
        where draft.IsPlaced(index)
        let visit = calls[index].Visit
        let arrival = SearchGrid.ArrivalAt(visit, draft.StepOf(index))
        select new PlannedStay(visit.CallId, berths[draft.BerthOf(index)].Code, arrival, visit.Stay);
}
