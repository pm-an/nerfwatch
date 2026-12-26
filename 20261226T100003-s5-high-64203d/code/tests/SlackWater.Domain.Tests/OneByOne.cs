namespace SlackWater.Domain.Tests;

/// <summary>The plan that the day planner has to beat: each call in order of request at its suggested slot.</summary>
internal static class OneByOne
{
    public static IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var planned = calls.OrderBy(call => call.Visit.RequestedArrival).Aggregate(state, (harbour, call) => Add(harbour, call.Visit));
        return [.. planned.PlannedStays.Skip(state.PlannedStays.Count)];
    }

    public static HarbourState Add(HarbourState state, Visit visit) =>
        new VisitPlanner().Suggest(state, visit) is { } slot
            ? state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] }
            : state;
}
