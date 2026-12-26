namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    private readonly VisitPlanner visits = new();

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToList();
        var options = calls.Select(call => CallOptions.Create(visits, state, berths, call))
            .Where(call => call.CanBePlaced)
            .ToArray();
        if (options.Length == 0)
        {
            return [];
        }

        var spots = new ScheduleSearch(options, berths.Count).Run();
        return [.. options.Zip(spots).Where(pair => pair.Second is not null)
            .Select(pair => Stay(pair.First.Call.Visit, berths, pair.Second.GetValueOrDefault()))];
    }

    private static PlannedStay Stay(Visit visit, List<Berth> berths, Spot spot) =>
        new(visit.CallId, berths[spot.Berth].Code, visit.RequestedArrival + (spot.Offset * OffsetMask.Step), visit.Stay);
}
