using SlackWater.Domain.DayPlanning;

namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        var ships = calls.Select(call => Ship.Of(harbour, call)).ToArray();
        var schedule = new Schedule(ships, harbour.Berths.Count);
        new Search(schedule, ships).Run();

        return
        [
            .. Enumerable.Range(0, ships.Length)
                .Where(schedule.IsPlaced)
                .Select(index => StayOf(ships[index].Call.Visit, harbour.Berths[schedule.BerthOf(index)], schedule.StepOf(index)))
                .OrderBy(stay => stay.Arrival),
        ];
    }

    private static PlannedStay StayOf(Visit visit, Berth berth, int step) =>
        new(visit.CallId, berth.Code, ArrivalGrid.At(visit.RequestedArrival, step), visit.Stay);
}
