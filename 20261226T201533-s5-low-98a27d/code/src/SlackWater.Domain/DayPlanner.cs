namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var fixedCalls = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var placeable = calls
            .DistinctBy(call => call.Visit.CallId)
            .Where(call => !fixedCalls.Contains(call.Visit.CallId))
            .Select(call => (Call: call, Options: SlotOptions.For(state, call)))
            .Where(entry => entry.Options.Count > 0)
            .ToList();
        var table = new ConflictTable([.. placeable.Select(entry => entry.Options)]);
        var chosen = new DayPlanSearch(table, placeable.Select(entry => entry.Call.Priority)).Run();
        return [.. placeable.Zip(chosen)
            .Where(entry => entry.Second != ConflictTable.NoOption)
            .Select(entry => ToStay(entry.First.Call.Visit, table.SlotOf(entry.Second)))];
    }

    private static PlannedStay ToStay(Visit visit, Slot slot) =>
        new(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay);
}
