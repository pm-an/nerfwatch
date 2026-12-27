namespace SlackWater.Domain.Planning;

/// <summary>
/// Simulated annealing that repeatedly takes some stays out of the plan and puts them back in another order.
/// The effort is counted in work units instead of time, so that equal input gives an equal plan.
/// </summary>
internal sealed class RuinAndRecreate
{
    private const long WorkBudget = 12_000_000;
    private const int MaxRounds = 400_000;
    private const int WorkPerInsert = 16;
    private const double StartTemperature = 3000;
    private const double EndTemperature = 200;

    private readonly CandidateCall[] calls;
    private readonly Random random = new(20270301);
    private readonly int[] pool;
    private readonly double[] keys;
    private readonly long smallestCost;
    private long work;
    private int pooled;

    private RuinAndRecreate(CandidateCall[] calls)
    {
        this.calls = calls;
        pool = new int[calls.Length];
        keys = new double[calls.Length];
        smallestCost = calls.Sum(call => (long)call.Priority * call.EarliestStep * ArrivalGrid.StepMinutes);
    }

    public static Timetable Solve(CandidateCall[] calls, int berthCount)
    {
        var search = new RuinAndRecreate(calls);
        var current = new Timetable(calls, berthCount);
        var trial = new Timetable(calls, berthCount);
        var best = new Timetable(calls, berthCount);
        search.FillInOrderOfRequest(current);
        best.CopyFrom(current);
        search.Improve(current, trial, best);
        return best;
    }

    private void FillInOrderOfRequest(Timetable timetable)
    {
        foreach (var call in Enumerable.Range(0, calls.Length).OrderBy(index => calls[index].Requested))
        {
            timetable.Insert(call, random);
        }
    }

    private void Improve(Timetable current, Timetable trial, Timetable best)
    {
        for (var round = 0; round < MaxRounds && work < WorkBudget && best.Cost > smallestCost; round++)
        {
            trial.CopyFrom(current);
            Ruin(trial);
            Recreate(trial);
            var done = Math.Max((double)work / WorkBudget, (double)round / MaxRounds);
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, done);
            if (trial.Cost - current.Cost < -temperature * Math.Log(1 - random.NextDouble()))
            {
                current.CopyFrom(trial);
                if (current.Cost < best.Cost)
                {
                    best.CopyFrom(current);
                }
            }
        }
    }

    /// <summary>Takes out a few stays: random ones, or ones close in time, preferably on one berth.</summary>
    private void Ruin(Timetable timetable)
    {
        var anchor = timetable.ArrivalOf(random.Next(calls.Length));
        var berth = random.Next(calls[0].Open.Length);
        var style = random.Next(3);
        pooled = 0;
        for (var call = 0; call < calls.Length; call++)
        {
            if (timetable.BerthOf(call) == Timetable.Unplaced)
            {
                continue;
            }

            var distance = Math.Abs(timetable.ArrivalOf(call) - anchor) * (0.7 + (0.6 * random.NextDouble()));
            keys[pooled] = style switch
            {
                0 => random.NextDouble(),
                1 => timetable.BerthOf(call) == berth ? distance / 8 : distance,
                _ => distance,
            };
            pool[pooled++] = call;
        }

        Array.Sort(keys, pool, 0, pooled);
        var removed = Math.Min(pooled, 2 + random.Next(random.Next(8) == 0 ? 12 : 9));
        for (var index = 0; index < removed; index++)
        {
            timetable.Remove(pool[index]);
        }
    }

    private void Recreate(Timetable timetable)
    {
        var order = random.Next(4);
        pooled = 0;
        for (var call = 0; call < calls.Length; call++)
        {
            if (timetable.BerthOf(call) != Timetable.Unplaced)
            {
                continue;
            }

            keys[pooled] = order switch
            {
                0 => random.NextDouble(),
                1 => calls[call].Requested + (random.NextDouble() * 8 * TimeSpan.TicksPerHour),
                2 => -calls[call].Priority * (0.4 + random.NextDouble()),
                _ => calls[call].Stay * random.NextDouble() / calls[call].Priority,
            };
            pool[pooled++] = call;
        }

        Array.Sort(keys, pool, 0, pooled);
        for (var index = 0; index < pooled; index++)
        {
            work += timetable.PlacedCount + WorkPerInsert;
            timetable.Insert(pool[index], random);
        }
    }
}
