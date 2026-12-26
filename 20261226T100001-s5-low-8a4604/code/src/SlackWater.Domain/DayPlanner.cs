namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var alreadyPlanned = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var finder = new CallOptionsFinder(state);
        var options = calls
            .Where(call => !alreadyPlanned.Contains(call.Visit.CallId))
            .DistinctBy(call => call.Visit.CallId)
            .Select(finder.Find)
            .Where(option => option.Count > 0)
            .ToArray();
        if (options.Length == 0)
        {
            return [];
        }

        var best = new DayPlanSearch(options, state.Berths.Count).Run();
        return [.. Enumerable.Range(0, options.Length)
            .Where(best.IsPlaced)
            .Select(call => ToStay(state, options[call], best.PlacementOf(call)))
            .OrderBy(stay => stay.Arrival)];
    }

    private static PlannedStay ToStay(HarbourState state, CallOptions options, Placement placement)
    {
        var visit = options.Call.Visit;
        var arrival = visit.RequestedArrival.AddTicks(options.Arrivals[placement.Option] - visit.RequestedArrival.UtcTicks);
        return new PlannedStay(visit.CallId, state.Berths[placement.Berth].Code, arrival, visit.Stay);
    }
}
