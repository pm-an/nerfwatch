namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var waiting = calls
            .DistinctBy(call => call.Visit.CallId)
            .ExceptBy(state.PlannedStays.Select(stay => stay.CallId), call => call.Visit.CallId);
        var candidates = new CandidateFinder(state, [.. waiting]).Find();
        if (candidates.Count == 0)
        {
            return [];
        }

        var plan = new DayPlanSearch([.. candidates], state.Berths.Count).Run();
        return [.. Enumerable.Range(0, candidates.Count)
            .Where(call => plan.Slots[call] != DayPlan.LeftOut)
            .Select(call => new PlannedStay(
                candidates[call].Visit.CallId,
                state.Berths[plan.Berths[call]].Code,
                candidates[call].Arrival(plan.Slots[call]),
                candidates[call].Visit.Stay))];
    }
}
