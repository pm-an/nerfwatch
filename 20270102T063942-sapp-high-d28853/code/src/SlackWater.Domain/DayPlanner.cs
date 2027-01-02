namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var harbour = new Harbour(state);
        var candidates = calls
            .OrderBy(call => call.Visit.RequestedArrival)
            .ThenBy(call => call.Visit.CallId)
            .Select((call, index) => Candidate.Create(harbour, call, index))
            .ToArray();
        var best = new DaySearch(candidates, harbour.Berths.Count).Run();

        return [.. candidates
            .Where(candidate => best[candidate.Index].IsPlaced)
            .Select(candidate => candidate.StayAt(harbour, best[candidate.Index]))];
    }
}
