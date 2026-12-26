namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    // About half of the ten seconds of processor time a harbour may take in a Debug build.
    private const long WorkLimit = 24_000_000;
    private const int Seed = 1;

    private readonly VisitPlanner _visitPlanner = new();

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToList();
        var alreadyPlanned = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        var waiting = calls.Where(call => !alreadyPlanned.Contains(call.Visit.CallId))
            .OrderBy(call => call.Visit.RequestedArrival)
            .ToList();
        var options = waiting.Select(call => CallOptions.Create(_visitPlanner, state, berths, call)).ToArray();
        var choices = new DayPlanSearch(options, berths.Count, WorkLimit, Seed).Run();
        return [.. waiting.Zip(options, choices)
            .Where(planned => planned.Third.Option != DaySchedule.LeftOut)
            .Select(planned => new PlannedStay(
                planned.First.Visit.CallId,
                berths[planned.Third.Berth].Code,
                new DateTimeOffset(planned.Second.Arrivals[planned.Third.Option], TimeSpan.Zero),
                planned.First.Visit.Stay))];
    }
}
