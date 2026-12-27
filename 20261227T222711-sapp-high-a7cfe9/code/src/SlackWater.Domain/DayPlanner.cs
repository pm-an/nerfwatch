using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        CallOptions[] options = [.. calls.Select(call => CallOptions.Find(harbour, call))];
        var placements = new ScheduleSearch(options, harbour.Berths.Count).Run();
        return
        [
            .. placements
                .Select((placement, call) => placement is null ? null : ToStay(harbour, calls[call].Visit, placement))
                .OfType<PlannedStay>()
                .OrderBy(stay => stay.Arrival),
        ];
    }

    private static PlannedStay ToStay(Harbour harbour, Visit visit, Placement placement) => new(
        visit.CallId,
        harbour.Berths[placement.Berth].Code,
        new DateTimeOffset(placement.Moored.Start, TimeSpan.Zero),
        visit.Stay);
}
