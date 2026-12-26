namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var finder = new ArrivalWindowFinder(state);
        List<PlaceableCall> placeable = [.. calls
            .ExceptBy(state.PlannedStays.Select(stay => stay.CallId), call => call.Visit.CallId)
            .Select(call => new PlaceableCall(call.Visit, call.Priority, finder.Find(call.Visit)))
            .Where(call => call.Windows.Length > 0)];
        if (placeable.Count == 0)
        {
            return [];
        }

        var schedule = new DaySearch(placeable, state.Berths.Count).Run();
        return [.. Enumerable.Range(0, placeable.Count)
            .Where(schedule.IsPlaced)
            .Select(call => new PlannedStay(
                placeable[call].Visit.CallId,
                state.Berths[schedule.Berth(call)].Code,
                new DateTimeOffset(schedule.Arrival(call), TimeSpan.Zero),
                placeable[call].Visit.Stay))];
    }
}
