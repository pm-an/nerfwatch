namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var known = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var waiting = calls.Where(call => known.Add(call.Visit.CallId)).ToList();
        var finder = new BerthingFinder(state);
        var ships = waiting.Select(finder.Find).ToArray();
        return [.. new PlanSearch(ships, state.Berths.Count).Run().Berthings.Select(berthing => berthing.Stay)];
    }
}
