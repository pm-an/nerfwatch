using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var candidates = Candidate.From(state, calls);
        var plan = new DaySearch(new Timetable(state, candidates), candidates).Run();
        return [.. candidates
            .Select((candidate, index) => (candidate.Visit, Placement: plan[index]))
            .Where(planned => planned.Placement.IsPlanned)
            .Select(planned => new PlannedStay(
                planned.Visit.CallId,
                state.Berths[planned.Placement.Berth].Code,
                planned.Visit.RequestedArrival + (planned.Placement.Offset * Offsets.Step),
                planned.Visit.Stay))
            .OrderBy(stay => stay.Arrival)];
    }
}
