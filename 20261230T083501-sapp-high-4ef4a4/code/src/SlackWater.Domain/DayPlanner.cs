namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    // Work is counted instead of time, so that the same input gives the same plan. The most work takes well
    // under half of the 10 seconds of processor time that a Debug build may use.
    private const long MostWork = 40_000_000;
    private const long WorkPerPairOfShips = 140_000;

    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        if (state.Tides.Count == 0 || calls.Count == 0)
        {
            return [];
        }

        var harbour = new Harbour(state);
        var grid = new CellGrid(state, calls);
        DayPlanCandidate[] ships =
        [
            .. calls
                .Select(call => new DayPlanCandidate(call, VisitPlanner.SuitableBerths(state, call.Visit), harbour, grid))
                .Where(ship => ship.FirstStep < ship.Steps),
        ];
        return ships.Length == 0
            ? []
            : new DayPlanSearch(ships, new DayPlanTimetable(ships, state, grid))
                .Run(Math.Min(MostWork, WorkPerPairOfShips * ships.Length * ships.Length));
    }
}
