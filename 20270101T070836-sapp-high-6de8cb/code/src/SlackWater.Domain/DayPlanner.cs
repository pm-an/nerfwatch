using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var harbour = new Harbour(state);
        var candidates = calls
            .Select(call => Candidate.Create(call, harbour, state.Berths, state.Rules))
            .Where(candidate => candidate.CanBePlaced)
            .ToArray();
        if (candidates.Length == 0)
        {
            return [];
        }

        // Shortest berth first, as in a suggestion, so that long berths stay free for long ships.
        var berthOrder = Enumerable.Range(0, state.Berths.Count)
            .OrderBy(berth => state.Berths[berth].Length)
            .ThenBy(berth => state.Berths[berth].Code, StringComparer.Ordinal)
            .ToArray();
        var schedule = new Search(candidates, berthOrder).Run();

        return
        [
            .. Enumerable.Range(0, candidates.Length)
                .Where(schedule.IsPlaced)
                .Select(call => Stay(candidates[call], state.Berths[schedule.BerthOf(call)], schedule.StepOf(call)))
                .OrderBy(stay => stay.Arrival)
                .ThenBy(stay => stay.BerthCode, StringComparer.Ordinal),
        ];
    }

    private static PlannedStay Stay(Candidate candidate, Berth berth, int step)
    {
        var visit = candidate.Call.Visit;
        return new PlannedStay(visit.CallId, berth.Code, visit.RequestedArrival + (step * VisitPlanner.Step), visit.Stay);
    }
}
