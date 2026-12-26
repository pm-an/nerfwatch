namespace SlackWater.Domain.Tests;

/// <summary>Places each ship at its suggested slot, which a day plan has to improve on.</summary>
internal static class OneByOne
{
    private static readonly VisitPlanner Planner = new();

    public static HarbourState Add(HarbourState state, Visit visit) =>
        Planner.Suggest(state, visit) is { } slot
            ? state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] }
            : state;

    public static IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls) =>
        [.. calls.Select(call => call.Visit)
            .OrderBy(visit => visit.RequestedArrival)
            .Aggregate(state, Add)
            .PlannedStays.Skip(state.PlannedStays.Count)];
}
