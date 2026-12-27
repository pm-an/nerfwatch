namespace SlackWater.Domain;

/// <summary>
/// Looks for a cheap day plan by simulated annealing: again and again a few calls are taken out of the plan and put
/// back at their earliest free slots in another order. A worse plan is accepted as well, less and less often. The
/// search is bounded by counted work instead of time, so that the same harbour always gives the same plan.
/// </summary>
internal sealed class DayPlanSearch
{
    /// <summary>About four seconds of a current processor in a Debug build.</summary>
    private const long MostWork = 34_000_000;

    /// <summary>Reaches the most work at 18 calls. A few calls need far less to find their best plan.</summary>
    private const long WorkPerPairOfCalls = 105_000;

    private const double FirstTemperature = 3000;
    private const double LastTemperature = 300;
    private const double PolishTemperature = 40;

    /// <summary>The share of the work after which only the best plan is refined.</summary>
    private const double PolishFrom = 0.9;

    private const double ShareOfForcedMoves = 0.25;
    private const double ShareOfLateStarts = 0.03;
    private const int MostTakenOut = 12;
    private const int MostCandidates = 16;

    private readonly CallOptions[] calls;
    private readonly int berthCount;
    private readonly RepeatableRandom random = new();
    private readonly DraftPlan current;
    private readonly DraftPlan trial;
    private readonly DraftPlan best;
    private readonly int[] taken;
    private readonly double[] order;

    public DayPlanSearch(CallOptions[] calls, int berthCount)
    {
        this.calls = calls;
        this.berthCount = berthCount;
        current = new DraftPlan(calls, berthCount);
        trial = new DraftPlan(calls, berthCount);
        best = new DraftPlan(calls, berthCount);
        taken = new int[calls.Length];
        order = new double[calls.Length];
    }

    public DraftPlan Run()
    {
        foreach (var call in Enumerable.Range(0, calls.Length).OrderBy(call => calls[call].Requested))
        {
            trial.PlaceEarliest(call, 0);
        }

        current.CopyFrom(trial);
        best.CopyFrom(trial);
        var lowestCost = calls.Sum(call => call.LowestCost);
        var mostWork = Math.Min(MostWork, WorkPerPairOfCalls * calls.Length * calls.Length);
        var polishing = false;
        while (trial.Work < mostWork && best.Cost > lowestCost)
        {
            var progress = trial.Work / (PolishFrom * mostWork);
            if (progress >= 1 && !polishing)
            {
                polishing = true;
                current.CopyFrom(best);
                trial.CopyFrom(best);
            }

            var temperature = polishing
                ? PolishTemperature
                : FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, progress);
            TryChange(current.Cost - (temperature * Math.Log(random.Fraction())));
        }

        return best;
    }

    private void TryChange(double costLimit)
    {
        var count = random.Fraction() < ShareOfForcedMoves ? ForceOneEarlier() : TakeOutNeighbours();
        PutBack(count, costLimit);
        if (trial.Cost >= costLimit)
        {
            trial.CopyFrom(current);
            return;
        }

        current.CopyFrom(trial);
        if (current.Cost < best.Cost)
        {
            best.CopyFrom(current);
        }
    }

    /// <summary>Gives one call an earlier slot and takes out every call in its way.</summary>
    /// <returns>How many calls were taken out.</returns>
    private int ForceOneEarlier()
    {
        var call = random.Below(calls.Length);
        var options = calls[call];
        var before = trial.StepOf(call) == CallOptions.None ? options.Berths.Length : trial.StepOf(call);
        var step = options.NextOpen[(int)(before * random.Fraction() * random.Fraction())];
        step = step == CallOptions.None || step >= before ? options.NextOpen[0] : step;
        if (step >= before)
        {
            return 0;
        }

        var berth = random.Below(berthCount);
        while ((options.Berths[step] & (1 << berth)) == 0)
        {
            berth = (berth + 1) % berthCount;
        }

        trial.TakeOut(call);
        var count = trial.TakeOutConflicts(call, step, berth, taken);
        trial.Place(call, step, berth);
        return count;
    }

    /// <summary>Takes out calls that use the harbour, or want to use it, around the same moment.</summary>
    /// <returns>How many calls were taken out.</returns>
    private int TakeOutNeighbours()
    {
        var most = 1 + random.Below(Math.Min(MostTakenOut, calls.Length));
        var candidates = 2 + random.Below(MostCandidates);
        var first = random.Below(calls.Length);
        var moment = trial.StepOf(first) == CallOptions.None || random.Below(2) == 0
            ? calls[first].Requested + (long)(random.Fraction() * random.Fraction() * TimeSpan.TicksPerDay)
            : trial.ArrivalOf(first);

        var count = 0;
        for (var next = first; next != CallOptions.None; next = count < most ? FindNear(moment, candidates, count) : CallOptions.None)
        {
            trial.TakeOut(next);
            taken[count++] = next;
        }

        return count;
    }

    private int FindNear(long moment, int candidates, int count)
    {
        var (nearest, shortest) = (CallOptions.None, long.MaxValue);
        for (var i = 0; i < candidates; i++)
        {
            var call = random.Below(calls.Length);
            var distance = trial.DistanceTo(call, moment);
            if (distance < shortest && Array.IndexOf(taken, call, 0, count) < 0)
            {
                (nearest, shortest) = (call, distance);
            }
        }

        return nearest;
    }

    /// <summary>Puts calls back until all are placed or the plan can no longer stay below the limit.</summary>
    private void PutBack(int count, double costLimit)
    {
        var rule = random.Below(4);
        var possibleGain = 0;
        for (var i = 0; i < count; i++)
        {
            var options = calls[taken[i]];
            possibleGain += options.CostOfLeavingOut - options.LowestCost;
            order[i] = rule switch
            {
                0 => (random.Fraction() * 2) - options.Call.Priority,
                1 => (random.Fraction() * 8) + ((double)options.Requested / TimeSpan.TicksPerHour),
                2 when i == 0 => -1,
                _ => random.Fraction(),
            };
        }

        Array.Sort(order, taken, 0, count);
        for (var i = 0; i < count && trial.Cost - possibleGain < costLimit; i++)
        {
            var options = calls[taken[i]];
            var from = random.Fraction() < ShareOfLateStarts ? random.Below(options.Berths.Length) / 4 : 0;
            trial.PlaceEarliest(taken[i], from);
            possibleGain -= options.CostOfLeavingOut - options.LowestCost;
        }
    }
}
