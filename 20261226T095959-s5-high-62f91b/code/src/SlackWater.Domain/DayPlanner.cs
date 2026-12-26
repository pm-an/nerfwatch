namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    // About 4 seconds of processor time in a Debug build, where the specification allows 10.
    private const long EffortLimit = 400_000_000;

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        Berth[] berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        var effort = new Effort(EffortLimit);
        ArrivalOptions[] options = [.. calls.Select(call => new ArrivalOptions(state, berths, call, effort))];
        return new DayPlanSearch(options, berths.Length, effort).Run().ToStays(berths);
    }
}
