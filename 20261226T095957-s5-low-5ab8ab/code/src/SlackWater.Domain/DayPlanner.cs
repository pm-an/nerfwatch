namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    private readonly VisitPlanner _visitPlanner = new();

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var alreadyPlanned = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var options = calls
            .DistinctBy(call => call.Visit.CallId)
            .Where(call => !alreadyPlanned.Contains(call.Visit.CallId))
            .Select(call => CallOptions.For(_visitPlanner, state, call))
            .Where(call => call.Arrivals.Length > 0)
            .ToArray();
        var placements = options.Length == 0 ? [] : new DaySearch(options, state.Berths.Count).Run();
        return [.. options.Zip(placements)
            .Where(pair => !pair.Second.IsLeftOut)
            .Select(pair => new PlannedStay(
                pair.First.Visit.CallId,
                state.Berths[pair.Second.Berth].Code,
                new DateTimeOffset(pair.First.Arrivals[pair.Second.Option], TimeSpan.Zero),
                pair.First.Visit.Stay))];
    }
}
