namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var alreadyPlanned = state.PlannedStays.Select(stay => stay.CallId);
        var waiting = calls.ExceptBy(alreadyPlanned, call => call.Visit.CallId).ToList();
        var choices = new SlotChoices(state, waiting);
        return new PlanSearch(choices).Run();
    }
}
