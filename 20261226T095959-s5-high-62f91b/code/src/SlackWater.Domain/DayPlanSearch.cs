namespace SlackWater.Domain;

/// <summary>
/// Improves a plan by taking a few related calls out and placing them again in another order. Worse plans
/// are accepted less and less often (simulated annealing), so the search can leave a local optimum.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int RoundEffort = 150;
    private const int RandomSeed = 1;
    private const double StartTemperature = 3000;
    private const double EndTemperature = 100;
    private const double SkipChance = 0.02;
    private const double RetryChance = 0.2;
    private const double FocusFirstChance = 0.5;
    private const double SameBerthChance = 0.25;
    private const double RequestedMomentChance = 0.33;
    private const int FocusTries = 3;
    private const int MostRemoved = 10;
    private const int OtherBerthPenalty = 4;

    private static readonly int PlacingOrders = Enum.GetValues<PlacingOrder>().Length;

    private readonly ArrivalOptions[] _options;
    private readonly Effort _effort;
    private readonly Random _random = new(RandomSeed);
    private readonly DraftPlan _best;
    private readonly DraftPlan _current;
    private readonly DraftPlan _trial;
    private readonly long[] _stays;
    private readonly double[] _keys;
    private readonly int[] _queue;

    public DayPlanSearch(ArrivalOptions[] options, int berthCount, Effort effort)
    {
        _options = options;
        _effort = effort;
        var conflicts = new ConflictTable(options, effort);
        _best = new DraftPlan(options, berthCount, conflicts, effort);
        _current = new DraftPlan(options, berthCount, conflicts, effort);
        _trial = new DraftPlan(options, berthCount, conflicts, effort);
        _stays = [.. options.Select(call => call.Visit.Stay.Ticks)];
        _keys = new double[options.Length];
        _queue = new int[options.Length];
    }

    public DraftPlan Run()
    {
        foreach (var call in Enumerable.Range(0, _options.Length).OrderBy(call => _options[call].Visit.RequestedArrival))
        {
            _best.PlaceFirst(call);
        }

        _current.CopyFrom(_best);
        var bestCost = Enumerable.Range(0, _options.Length).Sum(_best.CostOf);
        var currentCost = bestCost;
        var lowestCost = _options.Sum(call => call.LowestCost);
        while (_effort.IsLeft && bestCost > lowestCost)
        {
            _effort.Spend(RoundEffort);
            _trial.CopyFrom(_current);
            var focus = PickFocus();
            RemoveAround(focus);
            var limit = currentCost + AcceptedIncrease();
            var trialCost = PlaceMissing(focus, limit);
            if (trialCost >= limit)
            {
                continue;
            }

            _current.CopyFrom(_trial);
            currentCost = trialCost;
            if (currentCost < bestCost)
            {
                _best.CopyFrom(_current);
                bestCost = currentCost;
            }
        }

        return _best;
    }

    private double AcceptedIncrease()
    {
        var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, _effort.Progress);
        return -temperature * Math.Log(1 - _random.NextDouble());
    }

    /// <summary>Prefers a call that waits or is left out, as only those can become cheaper.</summary>
    private int PickFocus()
    {
        var focus = _random.Next(_options.Length);
        for (var tries = 1; tries < FocusTries && !_trial.IsLate(focus); tries++)
        {
            focus = _random.Next(_options.Length);
        }

        return focus;
    }

    private void RemoveAround(int focus)
    {
        var moment = PickMoment(focus);
        var prefersBerth = _trial.IsPlaced(focus) && _random.NextDouble() < SameBerthChance;
        var placed = 0;
        for (var call = 0; call < _options.Length; call++)
        {
            if (!_trial.IsPlaced(call))
            {
                continue;
            }

            var elsewhere = prefersBerth && _trial.BerthOf(call) != _trial.BerthOf(focus);
            _keys[placed] = call == focus ? double.MinValue : Distance(call, moment) * (elsewhere ? OtherBerthPenalty : 1);
            _queue[placed++] = call;
        }

        Array.Sort(_keys, _queue, 0, placed);
        var removed = Math.Min(placed, 1 + _random.Next(MostRemoved));
        for (var index = 0; index < removed; index++)
        {
            _trial.Remove(_queue[index]);
        }
    }

    /// <summary>The moment to make room at: where the call wants to be, where it is or where it could go.</summary>
    private long PickMoment(int focus)
    {
        var options = _options[focus];
        if (options.Count == 0 || _random.NextDouble() < RequestedMomentChance)
        {
            return options.Visit.RequestedArrival.UtcTicks;
        }

        return _trial.IsPlaced(focus) ? _trial.ArrivalOf(focus) : options.ArrivalOf(_random.Next(options.Count));
    }

    /// <summary>Time between the moment and the nearest end of the stay, varied so that each round removes other calls.</summary>
    private double Distance(int call, long moment)
    {
        var arrival = _trial.ArrivalOf(call);
        var departure = arrival + _stays[call];
        return Math.Min(Math.Abs(arrival - moment), Math.Abs(departure - moment)) * (0.3 + _random.NextDouble());
    }

    /// <summary>Returns the cost of the finished trial, or stops early once it cannot stay below the limit.</summary>
    private int PlaceMissing(int focus, double limit)
    {
        var order = (PlacingOrder)_random.Next(PlacingOrders);
        var missing = 0;
        var lowestCost = 0;
        for (var call = 0; call < _options.Length; call++)
        {
            if (_trial.IsPlaced(call) || !IsRetried(call, focus))
            {
                lowestCost += _trial.CostOf(call);
                continue;
            }

            lowestCost += _options[call].LowestCost;
            var goesFirst = call == focus && _random.NextDouble() < FocusFirstChance;
            _keys[missing] = goesFirst ? double.MinValue : OrderKey(_options[call], order);
            _queue[missing++] = call;
        }

        Array.Sort(_keys, _queue, 0, missing);
        for (var index = 0; index < missing && lowestCost < limit; index++)
        {
            var call = _queue[index];
            _trial.PlaceLoosely(call, _random, SkipChance);
            lowestCost += _trial.CostOf(call) - _options[call].LowestCost;
        }

        return lowestCost;
    }

    /// <summary>Most calls left out before stay left out, so only some of them are worth the effort each round.</summary>
    private bool IsRetried(int call, int focus) =>
        call == focus || _current.IsPlaced(call) || _random.NextDouble() < RetryChance;

    /// <summary>Calls with a lower key are placed first. Chance keeps rounds with the same order different.</summary>
    private double OrderKey(ArrivalOptions call, PlacingOrder order) => order switch
    {
        PlacingOrder.Priority => -call.Priority * (0.5 + _random.NextDouble()),
        PlacingOrder.RequestedArrival => call.Visit.RequestedArrival.UtcTicks + (_random.NextDouble() * TimeSpan.TicksPerDay / 2),
        PlacingOrder.PriorityPerHour => -call.Priority / (call.Visit.Stay.TotalHours + 2) * (0.5 + _random.NextDouble()),
        _ => _random.NextDouble(),
    };

    private enum PlacingOrder
    {
        Chance,
        Priority,
        RequestedArrival,
        PriorityPerHour,
    }
}
