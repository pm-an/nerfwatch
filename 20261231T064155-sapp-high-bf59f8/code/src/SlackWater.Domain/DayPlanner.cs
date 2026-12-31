namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        if (calls.Count == 0 || state.Berths.Count == 0)
        {
            return [];
        }

        var harbour = new HarbourModel(state);
        DayCandidate[] candidates =
        [
            .. calls.OrderBy(call => call.Visit.RequestedArrival).ThenBy(call => call.Visit.CallId)
                .Select(call => DayCandidate.Of(harbour, call)),
        ];
        var placements = new DaySearch(candidates, harbour.Berths.Count).Run();

        return
        [
            .. candidates.Zip(placements)
                .Where(pair => pair.Second.IsPlaced)
                .OrderBy(pair => pair.Second.Passage.Stay.Start)
                .Select(pair => new PlannedStay(
                    pair.First.Visit.CallId,
                    harbour.Berths[pair.Second.Berth].Code,
                    new DateTimeOffset(pair.Second.Passage.Stay.Start, TimeSpan.Zero),
                    pair.First.Visit.Stay)),
        ];
    }
}
