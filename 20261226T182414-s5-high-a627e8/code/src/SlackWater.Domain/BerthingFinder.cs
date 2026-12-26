namespace SlackWater.Domain;

/// <summary>Finds every berthing a call could take if no other waiting call were planned.</summary>
internal sealed class BerthingFinder(HarbourState state)
{
    private const int StepCount = 576;
    private const long LeftOutMinutes = 4320;
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    private static readonly string[] UnfitBerth = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];
    private static readonly string[] BerthCodes = [.. UnfitBerth, ViolationCodes.BerthDepth, ViolationCodes.BerthOccupied];
    private readonly VisitPlanner planner = new();

    public Ship Find(DayCall call, int ship)
    {
        var visit = call.Visit;
        var fitting = Enumerable.Range(0, state.Berths.Count)
            .Where(berth => !Check(visit, berth, visit.RequestedArrival).Intersect(UnfitBerth).Any())
            .OrderBy(berth => state.Berths[berth].Length)
            .ToList();
        var choices = new List<Berthing[]>();
        for (var step = 0; step <= StepCount; step++)
        {
            var delay = step * Step;
            var arrival = visit.RequestedArrival + delay;
            var cost = call.Priority * (long)delay.TotalMinutes;
            var open = OpenBerths(visit, fitting, arrival);
            if (open.Count > 0)
            {
                var rules = RulesAt(arrival);
                choices.Add([.. open.Select(berth =>
                    new Berthing(ship, berth, new PlannedStay(visit.CallId, state.Berths[berth].Code, arrival, visit.Stay), rules, cost))]);
            }
        }

        return new Ship(ship, [.. choices], call.Priority * LeftOutMinutes);
    }

    private List<int> OpenBerths(Visit visit, List<int> fitting, DateTimeOffset arrival)
    {
        var open = new List<int>();
        foreach (var berth in fitting)
        {
            var violations = Check(visit, berth, arrival);
            if (violations.Except(BerthCodes).Any())
            {
                return [];
            }

            if (violations.Count == 0)
            {
                open.Add(berth);
            }
        }

        return open;
    }

    private IReadOnlyList<string> Check(Visit visit, int berth, DateTimeOffset arrival) =>
        planner.Check(state, visit, state.Berths[berth].Code, arrival);

    private HarbourRules RulesAt(DateTimeOffset arrival) =>
        state.Rules.Where(rules => rules.ValidFrom <= arrival).MaxBy(rules => rules.ValidFrom)!;
}
