namespace SlackWater.Domain.Planning;

/// <summary>
/// Simulated annealing over whole plans. Every attempt takes some visits out of the plan and places them
/// again one by one, each at its earliest free arrival. Worse plans are accepted now and then, less often
/// as the search goes on.
/// </summary>
internal sealed class DaySearch
{
    // The search counts its work instead of reading a clock, so that the same input gives the same plan.
    // The limit takes about three seconds of processor time in a Debug build.
    private const long WorkLimit = 25_000_000;
    private const int WorkPerPlacing = 10;
    private const int AttemptsPerPair = 1000;

    // In units of cost: the increase that is still accepted about one time in three.
    private const double FirstTolerance = 2000;
    private const double LastTolerance = 40;

    private const double SkipChance = 0.04;

    private enum PlacingOrder
    {
        Random,
        ByPriority,
        ByRequest,
        ByStayPerPriority,
    }

    private readonly DayProblem problem;
    private readonly Dice dice = new();
    private readonly VisitPicker picker;
    private readonly double[] ranks;
    private DaySchedule current;
    private DaySchedule attempt;
    private long work;

    public DaySearch(DayProblem problem)
    {
        this.problem = problem;
        picker = new VisitPicker(problem, dice);
        ranks = new double[problem.Visits.Length];
        current = new DaySchedule(problem);
        attempt = new DaySchedule(problem);
    }

    /// <summary>The place of every visit of the problem in the best plan found.</summary>
    public Placement[] FindBest()
    {
        var cost = PlaceInOrderOfRequest();
        var best = current.Placements.ToArray();
        var bestCost = cost;
        var lowestCost = problem.Visits.Sum(visit => visit.LowestCost);
        var attemptLimit = (double)AttemptsPerPair * problem.Visits.Length * problem.Visits.Length;
        for (var count = 0; count < attemptLimit && work < WorkLimit && bestCost > lowestCost; count++)
        {
            var progress = Math.Max((double)work / WorkLimit, count / attemptLimit);
            var tolerance = FirstTolerance * Math.Pow(LastTolerance / FirstTolerance, progress);
            cost += TryChange(tolerance * -Math.Log(1 - dice.Fraction()));
            if (cost < bestCost)
            {
                bestCost = cost;
                current.Placements.CopyTo(best);
            }
        }

        return best;
    }

    private int PlaceInOrderOfRequest()
    {
        var cost = 0;
        foreach (var visit in Enumerable.Range(0, problem.Visits.Length).OrderBy(visit => problem.Visits[visit].Requested))
        {
            cost += Place(current, visit, current.FindEarliest(visit));
        }

        return cost;
    }

    /// <summary>Changes the current plan unless that costs more than the increase allowed. Returns the change in cost.</summary>
    private int TryChange(double allowedIncrease)
    {
        var picked = picker.Pick(current);
        var oldCost = 0;
        var newCost = 0;
        foreach (var visit in picked)
        {
            oldCost += problem.Visits[visit].CostOf(current[visit]);
            newCost += problem.Visits[visit].LowestCost;
        }

        attempt.CopyFrom(current);
        attempt.Remove(picked);
        Sort(picked);
        work += (long)problem.Visits.Length * problem.Rules.Length;
        foreach (var visit in picked)
        {
            newCost += Place(attempt, visit, FindPlacement(visit)) - problem.Visits[visit].LowestCost;
            work += WorkPerPlacing;
            if (newCost > oldCost + allowedIncrease)
            {
                return 0;
            }
        }

        (current, attempt) = (attempt, current);
        return newCost - oldCost;
    }

    private int Place(DaySchedule schedule, int visit, Placement placement)
    {
        if (!placement.IsNone)
        {
            schedule.Place(visit, placement);
        }

        return problem.Visits[visit].CostOf(placement);
    }

    private Placement FindPlacement(int visit)
    {
        var placement = attempt.FindEarliest(visit, dice, SkipChance);
        while (!placement.IsNone && dice.Chance(SkipChance))
        {
            placement = attempt.FindEarliest(visit, dice, SkipChance, placement.Arrival + 1);
        }

        return placement;
    }

    private void Sort(Span<int> picked)
    {
        var order = (PlacingOrder)dice.Roll(Enum.GetValues<PlacingOrder>().Length);
        for (var index = 0; index < picked.Length; index++)
        {
            ranks[index] = Rank(problem.Visits[picked[index]], order);
        }

        ranks.AsSpan(0, picked.Length).Sort(picked);
    }

    private double Rank(DayVisit visit, PlacingOrder order)
    {
        var noise = 0.7 + (0.6 * dice.Fraction());
        return order switch
        {
            PlacingOrder.ByPriority => -visit.Priority * noise,
            PlacingOrder.ByRequest => visit.Requested + (visit.StayCells * noise),
            PlacingOrder.ByStayPerPriority => visit.StayCells * noise / visit.Priority,
            _ => noise,
        };
    }
}
