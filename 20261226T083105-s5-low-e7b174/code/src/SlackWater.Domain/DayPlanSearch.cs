namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over whole plans. Each round takes a few calls out, puts them back one by one at their first
/// free slot, and keeps the result when it is cheaper, or dearer by no more than a random margin that shrinks over time.
/// </summary>
internal sealed class DayPlanSearch
{
    private const double StartTemperature = 2000;
    private const double EndTemperature = 150;
    private const double SkipChance = 0.03;
    private const double PushChance = 0.5;
    private const int MostRemoved = 8;

    private readonly CallOptions[] calls;
    private readonly HarbourTraffic traffic;
    private readonly Random random;
    private readonly List<int> pending = [];
    private readonly List<int> conflicts = [];
    private readonly List<(int Call, Placement Before)> touched = [];
    private readonly double[] order;
    private long cost;

    public DayPlanSearch(CallOptions[] calls, int berthCount, int seed)
    {
        this.calls = calls;
        traffic = new HarbourTraffic(calls, berthCount);
        random = new Random(seed);
        order = new double[calls.Length];
        cost = calls.Sum(call => call.Cost(CallOptions.StepCount));
    }

    public Placement[] Run(long workBudget)
    {
        var best = traffic.Snapshot();
        var bestCost = cost;
        var floor = calls.Sum(call => call.Cost(call.EarliestStep));
        while (bestCost > floor && traffic.Work < workBudget)
        {
            var progress = (double)traffic.Work / workBudget;
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            TryRound(cost - (temperature * Math.Log(1 - random.NextDouble())));
            if (cost < bestCost)
            {
                bestCost = cost;
                best = traffic.Snapshot();
            }
        }

        return best;
    }

    private void TryRound(double limit)
    {
        touched.Clear();
        pending.Clear();
        var before = cost;
        TakeOutLeftOut();
        if (random.NextDouble() >= PushChance || !PushForward(random.Next(calls.Length)))
        {
            TakeOutNeighbours(random.Next(calls.Length));
        }

        if (!PutBack(limit))
        {
            Undo();
            cost = before;
        }
    }

    private void TakeOutLeftOut()
    {
        for (var call = 0; call < calls.Length; call++)
        {
            if (!traffic[call].IsPlanned)
            {
                TakeOut(call);
            }
        }
    }

    /// <summary>Gives a call an earlier slot and takes out every call in its way.</summary>
    private bool PushForward(int call)
    {
        var berths = calls[call].Berths;
        var berth = berths[random.Next(berths.Length)];
        var current = traffic[call].Step;
        var step = calls[call].NextFree[berth][random.Next(current)];
        if (step >= current)
        {
            return false;
        }

        if (traffic[call].IsPlanned)
        {
            TakeOut(call);
        }

        pending.Remove(call);
        var placement = new Placement(berth, step);
        traffic.FindConflicts(call, placement, conflicts);
        conflicts.ForEach(TakeOut);
        Add(call, placement);
        return true;
    }

    /// <summary>Takes out the calls that move at about the same time as the given one.</summary>
    private void TakeOutNeighbours(int centre)
    {
        var moment = MomentOf(centre);
        for (var call = 0; call < calls.Length; call++)
        {
            order[call] = traffic[call].IsPlanned
                ? Math.Abs(MomentOf(call) - moment) * random.NextDouble()
                : double.MaxValue;
        }

        for (var count = random.Next(1, MostRemoved + 1); count > 0; count--)
        {
            var nearest = Array.IndexOf(order, order.Min());
            if (traffic[nearest].IsPlanned)
            {
                TakeOut(nearest);
                order[nearest] = double.MaxValue;
            }
        }
    }

    private double MomentOf(int call) => calls[call].ArrivalAt(traffic[call].IsPlanned ? traffic[call].Step : 0);

    /// <summary>Stops as soon as the cost must end above the limit.</summary>
    private bool PutBack(double limit)
    {
        SortPending();
        var least = cost;
        foreach (var call in pending)
        {
            least += calls[call].Cost(calls[call].EarliestStep) - calls[call].Cost(CallOptions.StepCount);
        }

        foreach (var call in pending)
        {
            var options = calls[call];
            least -= options.Cost(options.EarliestStep);
            if (least + options.Cost(options.EarliestStep) > limit)
            {
                return false;
            }

            var last = options.LastStepWithin(limit - least);
            var placement = traffic.FirstFree(call, options.EarliestStep, last);
            while (placement.IsPlanned && random.NextDouble() < SkipChance)
            {
                placement = traffic.FirstFree(call, placement.Step + 1, last);
            }

            least += options.Cost(placement.Step);
            if (placement.IsPlanned)
            {
                Add(call, placement);
            }
        }

        return cost <= limit;
    }

    private void SortPending()
    {
        var byRequest = random.Next(2) == 0;
        foreach (var call in pending)
        {
            var weight = byRequest ? 1 : calls[call].Cost(1);
            order[call] = random.NextDouble() / weight;
        }

        pending.Sort((left, right) => order[left].CompareTo(order[right]));
    }

    private void TakeOut(int call)
    {
        touched.Add((call, traffic[call]));
        pending.Add(call);
        if (traffic[call].IsPlanned)
        {
            cost += calls[call].Cost(CallOptions.StepCount) - calls[call].Cost(traffic[call].Step);
            traffic.Remove(call);
        }
    }

    private void Add(int call, Placement placement)
    {
        cost += calls[call].Cost(placement.Step) - calls[call].Cost(CallOptions.StepCount);
        traffic.Add(call, placement);
    }

    private void Undo()
    {
        foreach (var (call, _) in touched)
        {
            if (traffic[call].IsPlanned)
            {
                traffic.Remove(call);
            }
        }

        foreach (var (call, placement) in touched)
        {
            if (placement.IsPlanned)
            {
                traffic.Add(call, placement);
            }
        }
    }
}
