namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing that takes a few calls out of the plan and puts them back, each at its earliest free offset.
/// The effort is counted in work done, not in time, so that the same input gives the same plan.
/// </summary>
internal sealed class ScheduleSearch
{
    private const int LeftOutMinutes = 4320;
    private const int Seed = 1;
    private const int WorkBudget = 20_000_000;

    // Charged on top of the blocking, so that a search with hardly any calls to block still ends.
    private const int IterationWork = 20;
    private const int SmallestRuin = 2;
    private const int LargestRuin = 18;
    private const double StartTemperature = 3000;
    private const double EndTemperature = 10;

    private readonly CallOptions[] calls;
    private readonly int berthCount;
    private readonly Blocked[] blocked;
    private readonly Random random = new(Seed);
    private int work;

    public ScheduleSearch(CallOptions[] calls, int berthCount)
    {
        this.calls = calls;
        this.berthCount = berthCount;
        blocked = [.. calls.Select(call => new Blocked(call, berthCount))];
    }

    /// <summary>A spot for each call, in the order given, or null where the call is left out.</summary>
    public Spot?[] Run()
    {
        var current = new Spot?[calls.Length];
        Insert(current, [.. Enumerable.Range(0, calls.Length).OrderBy(call => calls[call].Requested)]);
        var currentCost = Cost(current);
        Spot?[] best = [.. current];
        var bestCost = currentCost;
        var candidate = new Spot?[calls.Length];
        while (work < WorkBudget && bestCost > 0)
        {
            work += IterationWork;
            current.CopyTo(candidate, 0);
            Insert(candidate, Reorder(Ruin(candidate)));
            var cost = Cost(candidate);
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, (double)work / WorkBudget);
            if (cost <= currentCost - (temperature * Math.Log(1 - random.NextDouble())))
            {
                (current, candidate) = (candidate, current);
                currentCost = cost;
            }

            if (currentCost < bestCost)
            {
                best = [.. current];
                bestCost = currentCost;
            }
        }

        return best;
    }

    private long Cost(Spot?[] plan)
    {
        long cost = 0;
        for (var call = 0; call < plan.Length; call++)
        {
            var minutes = plan[call] is { } spot ? spot.Offset * (int)OffsetMask.Step.TotalMinutes : LeftOutMinutes;
            cost += (long)calls[call].Call.Priority * minutes;
        }

        return cost;
    }

    /// <summary>Takes out calls that are near each other in time, or any calls, and returns them with those already out.</summary>
    private int[] Ruin(Spot?[] plan)
    {
        var size = random.Next(SmallestRuin, LargestRuin + 1);
        var centre = random.Next(calls.Length);
        var near = random.Next(4) > 0;
        var time = TimeOf(plan, centre);
        var keys = new double[calls.Length];
        var order = new int[calls.Length];
        for (var call = 0; call < calls.Length; call++)
        {
            order[call] = call;
            keys[call] = near ? Math.Abs(TimeOf(plan, call) - time) * (1 + random.NextDouble()) : random.NextDouble();
        }

        Array.Sort(keys, order);
        var removed = order.Where((call, rank) => rank < size || plan[call] is null).ToArray();
        foreach (var call in removed)
        {
            plan[call] = null;
        }

        return removed;
    }

    private double TimeOf(Spot?[] plan, int call) => calls[call].ArrivalTicks(plan[call]?.Offset ?? 0);

    private int[] Reorder(int[] removed)
    {
        random.Shuffle(removed);
        return random.Next(4) switch
        {
            0 => [.. removed.OrderByDescending(call => calls[call].Call.Priority)],
            1 => [.. removed.OrderBy(call => calls[call].Requested)],
            2 => [.. removed.OrderByDescending(call => (double)calls[call].Call.Priority / calls[call].Stay)],
            _ => removed,
        };
    }

    private void Insert(Spot?[] plan, int[] removed)
    {
        foreach (var call in removed)
        {
            blocked[call].Clear();
            for (var other = 0; other < plan.Length; other++)
            {
                if (plan[other] is { } spot)
                {
                    Block(call, other, spot);
                }
            }
        }

        for (var index = 0; index < removed.Length; index++)
        {
            var call = removed[index];
            plan[call] = Earliest(call);
            if (plan[call] is { } spot)
            {
                for (var later = index + 1; later < removed.Length; later++)
                {
                    Block(removed[later], call, spot);
                }
            }
        }
    }

    private void Block(int call, int other, Spot spot)
    {
        blocked[call].Add(calls[other], spot);
        work += calls[call].Spans.Length;
    }

    /// <summary>The first free offset over all berths; berths that tie are picked at random.</summary>
    private Spot? Earliest(int call)
    {
        var best = new Spot(0, OffsetMask.Count);
        var ties = 0;
        for (var berth = 0; berth < berthCount; berth++)
        {
            var offset = blocked[call].FirstOffset(berth);
            if (offset < best.Offset)
            {
                best = new Spot(berth, offset);
                ties = 1;
            }
            else if (offset == best.Offset && random.Next(++ties) == 0)
            {
                best = new Spot(berth, offset);
            }
        }

        return best.Offset < OffsetMask.Count ? best : null;
    }
}
