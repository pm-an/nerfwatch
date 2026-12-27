namespace SlackWater.Domain;

/// <summary>
/// A large neighbourhood search: take a few neighbouring stays out, put them back together with the calls
/// left out in another order, and anneal on the cost.
/// </summary>
internal sealed class RuinAndRecreate(Candidate[] candidates, Schedule schedule, int berthCount)
{
    // Effort is counted instead of timed, so that the same input gives the same plan. The budget is a few
    // seconds of a Debug build, well within the 10 that a harbour may take.
    private const long WorkBudget = 14_000_000;
    // What an iteration costs besides its probes, per call.
    private const int OverheadPerCall = 3;
    private const double StartTemperature = 1500;
    private const double EndTemperature = 15;
    private const int MostRemoved = 10;
    private const double SkipBerthChance = 0.03;
    private const int Seed = 20270301;

    private readonly Random random = new(Seed);
    private readonly Placement[] previous = new Placement[candidates.Length];
    private readonly Placement[] best = new Placement[candidates.Length];

    // Scratch buffers, so that an iteration allocates nothing.
    private readonly int[] removed = new int[candidates.Length];
    private readonly long[] distances = new long[candidates.Length];
    private readonly int[] pool = new int[candidates.Length];
    private readonly double[] order = new double[candidates.Length];
    private readonly bool[] wasRemoved = new bool[candidates.Length];
    private Span freed;
    private int removedCount;
    private int poolCount;

    /// <summary>The cheapest placements found, one per candidate.</summary>
    public Placement[] Search()
    {
        InsertInRequestedOrder();
        var current = schedule.Cost;
        var bestCost = current;
        var iterations = 0L;
        Remember(best);
        for (var work = 0L; work < WorkBudget && bestCost > 0; work = schedule.Probes + (++iterations * OverheadPerCall * candidates.Length))
        {
            Remember(previous);
            Ruin();
            Recreate();
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, (double)work / WorkBudget);
            if (schedule.Cost > current - (temperature * Math.Log(1 - random.NextDouble())))
            {
                Revert();
                continue;
            }

            current = schedule.Cost;
            if (current < bestCost)
            {
                bestCost = current;
                Remember(best);
            }
        }

        return best;
    }

    private void InsertInRequestedOrder()
    {
        foreach (var call in Enumerable.Range(0, candidates.Length).OrderBy(call => candidates[call].Requested))
        {
            Insert(call, 0, 0, (0, ArrivalGrid.LastStep));
        }
    }

    private void Remember(Placement[] placements)
    {
        for (var call = 0; call < placements.Length; call++)
        {
            placements[call] = schedule[call];
        }
    }

    private void Revert()
    {
        for (var i = 0; i < poolCount; i++)
        {
            if (schedule[pool[i]].IsPlaced)
            {
                schedule.Remove(pool[i]);
            }
        }

        for (var i = 0; i < removedCount; i++)
        {
            schedule.Place(removed[i], previous[removed[i]]);
        }
    }

    /// <summary>Removes the stays closest in time to a random call, sometimes only from one berth.</summary>
    private void Ruin()
    {
        var anchor = random.Next(candidates.Length);
        var placement = schedule[anchor];
        var moment = ArrivalOf(anchor, placement.IsPlaced ? placement.Step : random.Next(ArrivalGrid.LastStep / 2));
        var onlyBerth = random.Next(4) == 0 ? random.Next(berthCount) : -1;
        var found = 0;
        for (var call = 0; call < candidates.Length; call++)
        {
            var other = schedule[call];
            if (other.IsPlaced && (onlyBerth < 0 || other.Berth == onlyBerth))
            {
                // The random factor lets a stay a little further away take the place of a nearer one.
                distances[found] = (long)(Math.Abs(ArrivalOf(call, other.Step) - moment) * (0.5 + random.NextDouble()));
                removed[found++] = call;
            }
        }

        Array.Sort(distances, removed, 0, found);
        removedCount = Math.Min(found, random.Next(1, MostRemoved + 1));
        Release();
    }

    private void Release()
    {
        Array.Clear(wasRemoved);
        freed = new Span(long.MaxValue, long.MinValue);
        for (var i = 0; i < removedCount; i++)
        {
            var call = removed[i];
            var step = schedule[call].Step;
            var reach = candidates[call].Transit[step] + candidates[call].Turnaround[step];
            var arrival = ArrivalOf(call, step);
            freed = new Span(Math.Min(freed.Start, arrival - reach), Math.Max(freed.End, arrival + candidates[call].Stay + reach));
            wasRemoved[call] = true;
            schedule.Remove(call);
        }
    }

    /// <summary>
    /// The steps worth trying. A call that was already left out can only have gained room
    /// where its visit touches the time that was just freed.
    /// </summary>
    private (int First, int Last) Range(int call)
    {
        if (wasRemoved[call])
        {
            return (0, ArrivalGrid.LastStep);
        }

        if (removedCount == 0)
        {
            return (0, -1);
        }

        var candidate = candidates[call];
        var reach = candidate.Transit[0] + candidate.Turnaround[0];
        var first = (freed.Start - reach - candidate.Stay - candidate.Requested) / ArrivalGrid.StepTicks;
        var last = (freed.End + reach - candidate.Requested) / ArrivalGrid.StepTicks;
        return ((int)Math.Clamp(first, 0, ArrivalGrid.LastStep + 1), (int)Math.Clamp(last, -1, ArrivalGrid.LastStep));
    }

    private void Recreate()
    {
        poolCount = 0;
        var strategy = random.Next(4);
        for (var call = 0; call < candidates.Length; call++)
        {
            if (!schedule[call].IsPlaced && candidates[call].Berths.Length > 0)
            {
                order[poolCount] = OrderKey(call, strategy);
                pool[poolCount++] = call;
            }
        }

        Array.Sort(order, pool, 0, poolCount);
        for (var i = 0; i < poolCount; i++)
        {
            Insert(pool[i], random.Next(berthCount), SkipBerthChance, Range(pool[i]));
        }
    }

    private double OrderKey(int call, int strategy) => strategy switch
    {
        0 => random.NextDouble(),
        1 => -candidates[call].Call.Priority + random.NextDouble(),
        2 => -candidates[call].Call.Priority * random.NextDouble(),
        _ => candidates[call].Requested + (random.NextDouble() * 6 * TimeSpan.TicksPerHour),
    };

    /// <summary>Places the call as early as any berth allows. The first berth tried wins a tie.</summary>
    private void Insert(int call, int firstBerth, double skipChance, (int First, int Last) range)
    {
        var berths = candidates[call].Berths;
        var chosen = Placement.None;
        for (var i = 0; i < berths.Length; i++)
        {
            var berth = berths[(firstBerth + i) % berths.Length];
            if (skipChance > 0 && random.NextDouble() < skipChance)
            {
                continue;
            }

            var step = schedule.Earliest(call, berth, range.First, Math.Min(chosen.Step - 1, range.Last));
            if (step < chosen.Step)
            {
                chosen = new Placement(berth, step);
            }
        }

        if (chosen.IsPlaced)
        {
            schedule.Place(call, chosen);
        }
    }

    private long ArrivalOf(int call, int step) => candidates[call].Requested + (step * ArrivalGrid.StepTicks);
}
