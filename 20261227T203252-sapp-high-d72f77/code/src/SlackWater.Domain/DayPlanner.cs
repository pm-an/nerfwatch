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
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToArray();
        var candidates = calls.Select(call => Candidate.From(harbour, berths, call)).ToArray();
        var search = new RuinAndRecreate(candidates, new Schedule(harbour, candidates, berths.Length), berths.Length);
        return
        [
            .. search.Search()
                .Select((placement, call) => (placement, candidates[call]))
                .Where(entry => entry.placement.IsPlaced)
                .Select(entry => new PlannedStay(
                    entry.Item2.Call.Visit.CallId,
                    berths[entry.placement.Berth].Code,
                    new DateTimeOffset(entry.Item2.Requested + (entry.placement.Step * ArrivalGrid.StepTicks), TimeSpan.Zero),
                    entry.Item2.Call.Visit.Stay)),
        ];
    }
}
