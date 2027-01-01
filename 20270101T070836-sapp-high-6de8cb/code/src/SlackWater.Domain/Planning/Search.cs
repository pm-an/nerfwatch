namespace SlackWater.Domain.Planning;

/// <summary>
/// Large neighbourhood search: take some calls out of the plan, put them back in another order, and keep the result
/// by simulated annealing. The amount of work is fixed, so the same input always gives the same plan.
/// </summary>
internal sealed class Search
{
    private const long WorkBudget = 18_000_000;
    private const int Seed = 20270301;
    private const int LargestRuin = 10;
    private const double StartTemperature = 3000;
    private const double EndTemperature = 100;
    private const double SkipBerthChance = 0.04;
    private const double ShuffleBerthChance = 0.2;
    private const double ForceChance = 0.3;

    private readonly Candidate[] candidates;
    private readonly int[] berthOrder;
    private readonly int[] shuffled;
    private readonly int[] pool;
    private readonly double[] keys;
    private readonly Random random = new(Seed);

    public Search(Candidate[] candidates, int[] berthOrder)
    {
        this.candidates = candidates;
        this.berthOrder = berthOrder;
        shuffled = [.. berthOrder];
        pool = new int[candidates.Length];
        keys = new double[candidates.Length];
    }

    public Schedule Run()
    {
        var current = FirstPlan();
        var best = new Schedule(candidates);
        best.CopyFrom(current);
        var trial = new Schedule(candidates);
        var bound = candidates.Sum(candidate => Schedule.CostOf(candidate.Call.Priority, candidate.EarliestStep));
        long work = 0;
        while (best.Cost > bound && work < WorkBudget)
        {
            trial.CopyFrom(current);
            var before = trial.Work;
            if (random.NextDouble() < ForceChance)
            {
                Force(trial);
            }
            else
            {
                Ruin(trial);
            }

            Recreate(trial);
            work += trial.Work - before;
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, (double)work / WorkBudget);
            if (trial.Cost < current.Cost - (temperature * Math.Log(1 - random.NextDouble())))
            {
                (current, trial) = (trial, current);
                if (current.Cost < best.Cost)
                {
                    best.CopyFrom(current);
                }
            }
        }

        return best;
    }

    /// <summary>The better of two simple plans: by requested arrival, and by priority.</summary>
    private Schedule FirstPlan()
    {
        var byArrival = InOrder(candidate => candidate.Requested);
        var byPriority = InOrder(candidate => (-candidate.Call.Priority, candidate.Requested));
        return byPriority.Cost < byArrival.Cost ? byPriority : byArrival;
    }

    private Schedule InOrder<TKey>(Func<Candidate, TKey> key)
    {
        var schedule = new Schedule(candidates);
        foreach (var call in Enumerable.Range(0, candidates.Length).OrderBy(call => key(candidates[call])))
        {
            schedule.Insert(call, berthOrder);
        }

        return schedule;
    }

    /// <summary>Forces a late or left out call into an earlier step, on a berth that takes it.</summary>
    private void Force(Schedule schedule)
    {
        var call = LateCall(schedule);
        var open = candidates[call].Open;
        var berth = berthOrder[random.Next(berthOrder.Length)];
        while (open[berth] is null)
        {
            berth = random.Next(open.Length);
        }

        var limit = schedule.IsPlaced(call) ? schedule.StepOf(call) : StepSet.Count;
        var step = open[berth]!.First(random.Next(limit + 1));
        schedule.Force(call, berth, step < StepSet.Count ? step : open[berth]!.First(0));
    }

    /// <summary>A random call, drawn again a few times when it already has its best step.</summary>
    private int LateCall(Schedule schedule)
    {
        var call = random.Next(candidates.Length);
        for (var draw = 0; draw < 3 && schedule.IsPlaced(call) && schedule.StepOf(call) == candidates[call].EarliestStep; draw++)
        {
            call = random.Next(candidates.Length);
        }

        return call;
    }

    private void Ruin(Schedule schedule)
    {
        var size = Math.Min(candidates.Length, random.Next(2, LargestRuin + 1));
        var seed = random.Next(candidates.Length);
        var kind = random.Next(4);
        for (var call = 0; call < candidates.Length; call++)
        {
            pool[call] = call;
            keys[call] = kind == 0 ? random.NextDouble() : Distance(schedule, seed, call, kind);
        }

        Array.Sort(keys, pool);
        for (var index = 0; index < size; index++)
        {
            schedule.Remove(pool[index]);
        }
    }

    /// <summary>How far apart two calls are in hours; one kind of ruin keeps to a single berth.</summary>
    private double Distance(Schedule schedule, int seed, int call, int kind)
    {
        var hours = (double)Math.Abs(schedule.AnchorOf(call) - schedule.AnchorOf(seed)) / TimeSpan.TicksPerHour;
        return kind switch
        {
            1 => hours,
            2 => hours + (random.NextDouble() * 12),
            _ => hours + (schedule.BerthOf(call) == schedule.BerthOf(seed) ? 0 : 24),
        };
    }

    private void Recreate(Schedule schedule)
    {
        var length = 0;
        var kind = random.Next(5);
        for (var call = 0; call < candidates.Length; call++)
        {
            if (!schedule.IsPlaced(call))
            {
                pool[length] = call;
                keys[length] = OrderKey(schedule, call, kind);
                length++;
            }
        }

        Array.Sort(keys, pool, 0, length);
        for (var index = 0; index < length; index++)
        {
            var skipped = random.NextDouble() < SkipBerthChance ? random.Next(berthOrder.Length) : -1;
            schedule.Insert(pool[index], NextBerthOrder(), skipped);
        }
    }

    private double OrderKey(Schedule schedule, int call, int kind)
    {
        var candidate = candidates[call];
        var noise = random.NextDouble();
        return kind switch
        {
            0 => noise,
            1 => -candidate.Call.Priority + (noise * 1.5),
            2 => ((double)candidate.Requested / TimeSpan.TicksPerHour) + (noise * 6),
            3 => ((double)schedule.AnchorOf(call) / TimeSpan.TicksPerHour) + (noise * 2),
            _ => -candidate.Call.Priority / (double)candidate.Stay * (0.5 + noise),
        };
    }

    private int[] NextBerthOrder()
    {
        if (random.NextDouble() >= ShuffleBerthChance)
        {
            return berthOrder;
        }

        random.Shuffle(shuffled);
        return shuffled;
    }
}
