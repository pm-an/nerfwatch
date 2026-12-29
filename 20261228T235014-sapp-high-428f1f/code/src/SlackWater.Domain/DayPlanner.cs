namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        var ships = calls.Select(call => new WaitingShip(harbour, call)).ToArray();
        var plan = new PlanSearch(ships, harbour.BerthsByPreference.Count).Run();
        return [.. ships.SelectMany((ship, i) => StayOf(harbour, ship, plan[i]))];
    }

    private static IEnumerable<PlannedStay> StayOf(Harbour harbour, WaitingShip ship, TakenSlot? slot) => slot is null
        ? []
        : [
            new PlannedStay(
                ship.Visit.CallId,
                harbour.BerthsByPreference[slot.Berth].Code,
                new DateTimeOffset(ship.ArrivalAt(slot.Step), TimeSpan.Zero),
                ship.Visit.Stay),
        ];
}
