using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        CallOptions[] placeable = [.. calls.Select(call => new CallOptions(harbour, call)).Where(call => call.Options.Length > 0)];
        if (placeable.Length == 0)
        {
            return [];
        }

        var placements = new PlanSearch(placeable, harbour.Berths.Count).Run();
        return [.. placeable.Zip(placements).Where(pair => pair.Second is not null).Select(pair => ToStay(harbour, pair.First, pair.Second!))];
    }

    private static PlannedStay ToStay(Harbour harbour, CallOptions call, Placement placement) => new(
        call.Call.Visit.CallId,
        harbour.Berths[placement.Berth].Code,
        new DateTimeOffset(placement.Option.Arrival, TimeSpan.Zero),
        call.Call.Visit.Stay);
}
