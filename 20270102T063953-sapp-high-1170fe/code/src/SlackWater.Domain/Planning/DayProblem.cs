namespace SlackWater.Domain.Planning;

/// <summary>The day plan as a puzzle of whole cells. Calls that fit nowhere, even alone, are not part of it.</summary>
internal sealed class DayProblem
{
    private sealed record PossibleArrival(int Step, int Berth, int Rules);

    private readonly CellGrid? grid;
    private readonly Berth[] berths;

    public DayProblem(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        HarbourRules[] rules = [.. state.Rules];
        berths = state.Berths.InOrderOfChoice();
        var possible = calls
            .Select(call => (Call: call, Arrivals: FindArrivals(harbour, call.Visit, rules)))
            .Where(candidate => candidate.Arrivals.Count > 0)
            .ToList();
        if (possible.Count == 0)
        {
            return;
        }

        grid = new CellGrid([.. possible.Select(candidate => candidate.Call)], rules);
        Rules = [.. rules.Select(version => new RuleCells(grid.CellsFor(version.Transit), grid.CellsFor(version.Turnaround)))];
        Visits = [.. possible.Select(candidate => ToVisit(candidate.Call, candidate.Arrivals))];
        Length = Visits.Max(visit => visit.Options.Max(option => option.Last) + visit.StayCells) + 1;
    }

    public DayVisit[] Visits { get; } = [];

    public RuleCells[] Rules { get; } = [];

    public int BerthCount => berths.Length;

    /// <summary>The number of cells from the first requested arrival to the last possible departure.</summary>
    public int Length { get; }

    public int Slack => grid?.Slack ?? 0;

    public PlannedStay ToStay(DayVisit visit, Placement placement) =>
        new(
            visit.Visit.CallId,
            berths[placement.Berth].Code,
            ArrivalSteps.At(visit.Visit.RequestedArrival, visit.StepOf(placement)),
            visit.Visit.Stay);

    private List<PossibleArrival> FindArrivals(Harbour harbour, Visit visit, HarbourRules[] rules)
    {
        var found = new List<PossibleArrival>();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var arrival = ArrivalSteps.At(visit.RequestedArrival, step);
            var check = harbour.Arrive(visit, arrival);
            if (!check.CanPass)
            {
                continue;
            }

            var inForce = Array.IndexOf(rules, harbour.RulesAt(arrival));
            for (var berth = 0; berth < berths.Length; berth++)
            {
                if (check.Fits(berths[berth]))
                {
                    found.Add(new PossibleArrival(step, berth, inForce));
                }
            }
        }

        return found;
    }

    private DayVisit ToVisit(DayCall call, List<PossibleArrival> arrivals)
    {
        var requested = grid!.CellOf(call.Visit.RequestedArrival);
        var stayCells = grid.CellOf(call.Visit.RequestedArrival + call.Visit.Stay) - requested;
        var options = arrivals
            .GroupBy(arrival => (arrival.Rules, arrival.Berth))
            .OrderBy(group => group.First().Step)
            .ThenBy(group => group.Key.Berth)
            .Select(group => ToOption(group.Key.Berth, group.Key.Rules, [.. group.Select(arrival => requested + (arrival.Step * grid.CellsPerStep))]));
        return new DayVisit(call.Visit, call.Priority, requested, stayCells, grid.CellsPerStep, [.. options]);
    }

    private static BerthOption ToOption(int berth, int rules, int[] arrivals)
    {
        var cells = new CellSet(arrivals[^1] + 1);
        foreach (var arrival in arrivals)
        {
            cells.Add(arrival);
        }

        return new BerthOption(berth, rules, arrivals[0], arrivals[^1], cells);
    }
}
