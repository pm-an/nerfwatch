namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        // A call that is planned anew must not be in its own way.
        var ids = calls.Select(call => call.Visit.CallId).ToHashSet();
        var harbour = new Harbour(state with { PlannedStays = [.. state.PlannedStays.Where(stay => !ids.Contains(stay.CallId))] });
        var options = calls
            .Select(call => DayOption.For(harbour, state.Berths, call))
            .OfType<DayOption>()
            .ToArray();
        if (options.Length == 0)
        {
            return [];
        }

        var origin = options.Min(option => option.Call.Visit.RequestedArrival.UtcTicks - (option.Transit.Max() * TimeSpan.TicksPerMinute));
        foreach (var option in options)
        {
            option.Anchor(origin);
        }

        var (berths, steps) = new DaySearch(options, state.Berths.Count).Run();
        return [.. Enumerable.Range(0, options.Length)
            .Where(index => steps[index] != DaySchedule.Unplaced)
            .Select(index => Stay(options[index].Call.Visit, state.Berths[berths[index]], steps[index]))];
    }

    private static PlannedStay Stay(Visit visit, Berth berth, int step) =>
        new(visit.CallId, berth.Code, new DateTimeOffset(ArrivalSteps.ArrivalAt(visit, step), TimeSpan.Zero), visit.Stay);
}
