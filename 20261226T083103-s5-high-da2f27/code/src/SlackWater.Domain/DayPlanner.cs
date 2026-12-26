namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        if (calls.Count == 0 || state.Berths.Count == 0)
        {
            return [];
        }

        var openings = new DayOpenings(state, calls);
        var schedule = new DaySchedule(openings, new DaySeparations(openings));
        return new DaySearch(schedule).Run().Placements
            .Select((placement, call) => (placement, calls[call].Visit))
            .Where(planned => planned.placement.IsPlanned)
            .Select(planned => new PlannedStay(
                planned.Visit.CallId,
                openings.Berths[planned.placement.Berth].Code,
                DayOpenings.ArrivalAt(planned.Visit, planned.placement.Step),
                planned.Visit.Stay))
            .ToList();
    }
}
