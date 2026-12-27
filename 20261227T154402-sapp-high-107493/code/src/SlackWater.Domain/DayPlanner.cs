using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        CandidateCall[] candidates =
            [.. calls.Select(call => new CandidateCall(harbour, call)).Where(call => call.CanBePlaced)];
        if (candidates.Length == 0)
        {
            return [];
        }

        var plan = RuinAndRecreate.Solve(candidates, harbour.Berths.Count);
        return [.. Enumerable.Range(0, candidates.Length)
            .Where(call => plan.BerthOf(call) != Timetable.Unplaced)
            .Select(call => new PlannedStay(
                candidates[call].Visit.CallId,
                harbour.Berths[plan.BerthOf(call)].Code,
                ArrivalGrid.Arrival(candidates[call].Visit, plan.StepOf(call)),
                candidates[call].Visit.Stay))];
    }
}
