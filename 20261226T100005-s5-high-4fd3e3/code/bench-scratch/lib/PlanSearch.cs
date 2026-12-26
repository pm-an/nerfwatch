namespace SlackWater.Domain;

/// <summary>
/// Improves a plan by simulated annealing: takes a few calls out, puts them back in another order, and keeps the result when it
/// is cheaper or, early in the search, not much dearer. Costs are those of <see cref="WaitingCall.ExtraCost"/>.
/// </summary>
internal sealed class PlanSearch
{
    public static int Seed = 1;
    public static double FirstTemperature = 400;
    public static double LastTemperature = 20;

    public static long EffortPerMove = 60;
    public static long EffortPerCall = 12_000_000;

    /// <summary>Stands in for a clock, so that every run gives the same plan. Measured at 3 to 5 seconds in a Debug build.</summary>
    public static long LargestEffort = 240_000_000;

    private readonly WaitingCall[] calls;
    private readonly DaySchedule schedule;
    private readonly Random random = new(Seed);
    private readonly MoveSelector selector;
    private readonly Placement[] placements;
    private readonly long[] costs;
    private long totalCost;

    public PlanSearch(WaitingCall[] calls, int berths)
    {
        this.calls = calls;
        schedule = new DaySchedule(calls, berths);
        selector = new MoveSelector(calls, schedule, random);
        placements = new Placement[calls.Length];
        Array.Fill(placements, Placement.None);
        costs = [.. calls.Select(call => call.ExtraCost(Placement.None))];
        totalCost = costs.Sum();
    }

    /// <summary>The best placement found for each call.</summary>
    public Placement[] Run()
    {
        var best = placements.ToArray();
        var bestCost = totalCost;
        var effortLimit = Math.Min(LargestEffort, EffortPerCall * calls.Length);
        var effort = 0L;
        for (var moves = 1L; bestCost > 0 && effort < effortLimit; moves++)
        {
            var temperature = FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, effort / (double)effortLimit);
            TryMove(totalCost - (long)(temperature * Math.Log(1 - random.NextDouble())));
            effort = schedule.Effort + (moves * EffortPerMove);
            if (totalCost < bestCost)
            {
                bestCost = totalCost;
                placements.CopyTo(best, 0);
            }
        }

        return best;
    }

    private void TryMove(long allowedCost)
    {
        selector.Select(costs, random.NextInt64(totalCost));
        var cost = totalCost;
        foreach (var call in selector.Moved)
        {
            cost -= costs[call];
            schedule.Remove(call);
        }

        cost = PutBack(cost, allowedCost);
        if (cost <= allowedCost)
        {
            Keep(cost);
        }
        else
        {
            Undo();
        }
    }

    /// <summary>Places the moved calls one by one and returns the cost. Stops as soon as the cost is above what is allowed.</summary>
    private long PutBack(long cost, long allowedCost)
    {
        var moved = selector.Moved;
        var next = 0;
        if (selector.Pinned.Exists)
        {
            schedule.Place(moved[0], selector.Pinned);
            cost += calls[moved[0]].ExtraCost(selector.Pinned);
            next = 1;
        }

        if (cost > allowedCost)
        {
            return cost;
        }

        schedule.RebuildChannel();
        for (; next < moved.Length && cost <= allowedCost; next++)
        {
            var call = calls[moved[next]];
            var affordableSteps = (allowedCost - cost) / (double)call.Priority;
            var limit = (int)Math.Min(ArrivalSteps.Count, call.FirstStep + affordableSteps + 1);
            var placement = schedule.FirstFree(moved[next], limit, random);
            cost += call.ExtraCost(placement);
            if (placement.Exists)
            {
                schedule.Place(moved[next], placement);
                schedule.BlockChannel(moved[next]);
            }
        }

        return cost;
    }

    private void Keep(long cost)
    {
        totalCost = cost;
        foreach (var call in selector.Moved)
        {
            placements[call] = schedule.PlacementOf(call);
            costs[call] = calls[call].ExtraCost(placements[call]);
        }
    }

    private void Undo()
    {
        foreach (var call in selector.Moved)
        {
            schedule.Remove(call);
        }

        foreach (var call in selector.Moved)
        {
            if (placements[call].Exists)
            {
                schedule.Place(call, placements[call]);
            }
        }
    }
}
