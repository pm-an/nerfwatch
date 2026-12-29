namespace SlackWater.Domain;

/// <summary>
/// Large neighbourhood search: take some stays out, put them back one by one in another order, and keep the result
/// by the rule of simulated annealing. It stops after a fixed amount of work, so equal input gives an equal plan.
/// </summary>
internal sealed class PlanSearch
{
    private const long WorkLimit = 45_000_000;
    private const int RoundsPerCallSquared = 200;
    private const double StartTemperature = 3000;
    private const double EndTemperature = 300;

    private readonly PlanCall[] _calls;
    private readonly Schedule _schedule;
    private readonly Removal _removal;
    private readonly Random _random = new(20270301);

    public PlanSearch(PlanCall[] calls, int berthCount)
    {
        _calls = calls;
        _schedule = new Schedule(calls, berthCount);
        _removal = new Removal(calls, _schedule, _random, berthCount);
    }

    public Placement[] Run()
    {
        InsertInRequestOrder();
        var current = _schedule.Snapshot();
        var best = _schedule.Snapshot();
        var (currentCost, bestCost) = (_schedule.Cost, _schedule.Cost);
        var unbeatable = _calls.Sum(call => call.CostAt(call.EarliestStep));
        var rounds = RoundsPerCallSquared * _calls.Length * _calls.Length;

        for (var round = 0; round < rounds && _schedule.Work < WorkLimit && bestCost > unbeatable; round++)
        {
            // The schedule equals the current one here, so that also tells where each stay was.
            Rebuild(current);
            var progress = Math.Max((double)_schedule.Work / WorkLimit, (double)round / rounds);
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            if (_schedule.Cost - currentCost <= -temperature * Math.Log(1 - _random.NextDouble()))
            {
                _schedule.SaveTo(current);
                currentCost = _schedule.Cost;
            }
            else
            {
                _schedule.Restore(current, currentCost);
            }

            if (currentCost < bestCost)
            {
                current.CopyTo(best, 0);
                bestCost = currentCost;
            }
        }

        return best;
    }

    // The first schedule is the one a planner gets by taking each suggestion in turn.
    private void InsertInRequestOrder()
    {
        foreach (var call in Enumerable.Range(0, _calls.Length))
        {
            _schedule.Insert(call, null);
        }
    }

    private void Rebuild(Placement[] before)
    {
        var pool = _removal.TakeOut();
        Order(pool, before);
        foreach (var call in pool)
        {
            _schedule.Insert(call, _random);
        }
    }

    // No single order is good for every harbour, so each round draws one of five.
    private void Order(List<int> pool, Placement[] before)
    {
        var style = _random.Next(5);
        var calls = pool.ToArray();
        var keys = Array.ConvertAll(calls, call => Key(style, _calls[call], before[call]));
        Array.Sort(keys, calls);
        pool.Clear();
        pool.AddRange(calls);
    }

    private double Key(int style, PlanCall call, Placement before)
    {
        var chance = _random.NextDouble();
        return style switch
        {
            0 => chance,
            1 => -call.Call.Priority - (2 * chance),
            2 => call.Requested + (chance * 12 * TimeSpan.TicksPerHour),
            3 => -call.Call.Priority / ((double)call.Stay + (8 * TimeSpan.TicksPerHour)) * (1 + chance),
            _ => (before.IsPlaced ? before.Movement.Arrival : call.Requested) + (chance * 3 * TimeSpan.TicksPerHour),
        };
    }
}
