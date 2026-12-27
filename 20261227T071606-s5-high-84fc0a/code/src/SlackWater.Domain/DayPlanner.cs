namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    // The time limit is kept by counting work, because a clock would make the plan depend on the machine.
    private const long WorkLimit = 100_000_000;
    private const long WorkPerCheck = 200;

    private readonly VisitPlanner _visitPlanner = new();

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var fixedCalls = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var waiting = calls.Where(call => !fixedCalls.Contains(call.Visit.CallId)).DistinctBy(call => call.Visit.CallId).ToList();
        if (waiting.Count == 0)
        {
            return [];
        }

        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToList();
        var reader = new CallOptionsReader(_visitPlanner, state, berths, waiting.Min(call => call.Visit.RequestedArrival));
        var options = waiting.Select(reader.Read).Where(option => option.CanBePlanned).ToArray();
        if (options.Length == 0)
        {
            return [];
        }

        var placements = new DaySearch(options, berths.Count, WorkLimit - (reader.Checks * WorkPerCheck)).Run();
        return [.. options.Zip(placements)
            .Where(pair => pair.Second.IsPlanned)
            .Select(pair => pair.First.ToStay(berths[pair.Second.Berth].Code, pair.Second.Step))];
    }
}
