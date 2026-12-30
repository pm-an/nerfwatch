using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        if (calls.Count == 0 || state.Berths.Count == 0)
        {
            return [];
        }

        var harbour = new Harbour(state);
        var candidates = calls.Select(call => new Candidate(harbour, call)).ToArray();
        if (candidates.All(candidate => candidate.EarliestStep < 0))
        {
            return [];
        }

        var placements = new DaySearch(candidates, harbour.Berths.Count).Run();
        return
        [
            .. candidates.Zip(placements)
                .Where(pair => pair.Second.IsPlaced)
                .Select(pair => new PlannedStay(
                    pair.First.Call.Visit.CallId,
                    harbour.Berths[pair.Second.Berth].Code,
                    new DateTimeOffset(ArrivalSteps.Arrival(pair.First.Call.Visit, pair.Second.Step), TimeSpan.Zero),
                    pair.First.Call.Visit.Stay))
                .OrderBy(stay => stay.Arrival)
                .ThenBy(stay => stay.BerthCode, StringComparer.Ordinal),
        ];
    }
}
