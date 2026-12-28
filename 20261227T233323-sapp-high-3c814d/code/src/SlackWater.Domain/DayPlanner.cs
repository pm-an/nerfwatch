using SlackWater.Domain.DayPlanning;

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

        // A call without any free slot cannot take part in the search.
        var options = calls.Select(call => CallOptions.For(harbour, call)).Where(option => option.Berths.Length > 0).ToArray();
        var places = new LargeNeighbourhoodSearch(options, harbour.Berths.Count).Run();

        return [.. options
            .Zip(places)
            .Where(pair => pair.Second.IsPlaced)
            .Select(pair => Stay(harbour, pair.First.Visit, pair.Second))
            .OrderBy(stay => stay.Arrival)];
    }

    private static PlannedStay Stay(HarbourModel harbour, Visit visit, Place place)
    {
        var arrival = new DateTimeOffset(ArrivalSteps.Ticks(visit.RequestedArrival, place.Step), TimeSpan.Zero);
        return new PlannedStay(visit.CallId, harbour.Berths[place.Berth].Code, arrival, visit.Stay);
    }
}
