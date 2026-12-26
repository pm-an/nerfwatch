namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over whole plans: take a few calls out, put them back in another order,
/// and accept a slightly worse plan less and less often. The fixed seed keeps the result repeatable.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int Seed = 1;
    private const int MinTakenOut = 2;
    private const int OrderCount = 4;
    private const long MaxWork = 30_000_000;
    private const long WorkPerCallPair = 90_000;
    private const double StartTemperature = 4000;
    private const double EndTemperature = 300;
    private const double ForcedShare = 0.5;
    private const double RetryShare = 0.1;
    private const int MaxTakenOut = 12;
    private const int MaxExtraTakenOut = 5;

    private readonly CallOptions[] _calls;
    private readonly Random _random = new(Seed);
    private readonly DaySchedule _current;
    private readonly DaySchedule _trial;
    private readonly DaySchedule _best;
    private readonly int[] _waiting;
    private readonly double[] _waitingKeys;
    private readonly int[] _nearest;
    private readonly double[] _distances;

    public DayPlanSearch(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _current = new DaySchedule(calls, berthCount);
        _trial = new DaySchedule(calls, berthCount);
        _best = new DaySchedule(calls, berthCount);
        _waiting = new int[calls.Length];
        _waitingKeys = new double[calls.Length];
        _nearest = new int[calls.Length];
        _distances = new double[calls.Length];
    }

    public DaySchedule Run()
    {
        var workLimit = Math.Min(MaxWork, WorkPerCallPair * _calls.Length * _calls.Length);
        var lowestCost = _calls.Sum(call => call.Costs[0]);
        PlaceWaiting(double.PositiveInfinity);
        Accept();
        while (_trial.Work < workLimit && _best.Cost > lowestCost)
        {
            var progress = (double)_trial.Work / workLimit;
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            var costLimit = _current.Cost - (temperature * Math.Log(1 - _random.NextDouble()));
            if (_random.NextDouble() < ForcedShare)
            {
                ForceEarlier();
            }
            else
            {
                TakeOutNeighbours(MomentOf(_random.Next(_calls.Length)), _random.Next(MinTakenOut, MaxTakenOut + 1));
            }

            PlaceWaiting(costLimit);
            if (_trial.Cost < costLimit)
            {
                Accept();
            }
            else
            {
                _trial.CopyFrom(_current);
            }
        }

        return _best;
    }

    private void Accept()
    {
        _current.CopyFrom(_trial);
        if (_current.Cost < _best.Cost)
        {
            _best.CopyFrom(_current);
        }
    }

    /// <summary>Moves one call to an earlier option and takes out every call that is in its way.</summary>
    private void ForceEarlier()
    {
        var call = _random.Next(_calls.Length);
        var options = _calls[call];
        var earlier = _trial.IsPlaced(call) ? _trial.PlacementOf(call).Option : options.Count;
        if (earlier == 0)
        {
            TakeOutNeighbours(MomentOf(call), _random.Next(MinTakenOut, MaxTakenOut + 1));
            return;
        }

        var option = (int)(earlier * _random.NextDouble() * _random.NextDouble());
        var berths = options.Berths[option];
        var target = new Placement(option, berths[_random.Next(berths.Length)]);
        if (_trial.IsPlaced(call))
        {
            _trial.Remove(call);
        }

        TakeOutNeighbours(options.Arrivals[option], _random.Next(MaxExtraTakenOut + 1));
        for (var other = 0; other < _calls.Length; other++)
        {
            if (_trial.IsPlaced(other) && _trial.Conflicts(call, target, other))
            {
                _trial.Remove(other);
            }
        }

        _trial.Place(call, target);
    }

    /// <summary>Takes out calls that move at about the same moment, because they compete for the same water.</summary>
    private void TakeOutNeighbours(long centre, int count)
    {
        for (var call = 0; call < _calls.Length; call++)
        {
            _nearest[call] = call;
            _distances[call] = Math.Abs(MomentOf(call) - centre) * _random.NextDouble();
        }

        Array.Sort(_distances, _nearest);
        for (var index = 0; index < Math.Min(count, _calls.Length); index++)
        {
            if (_trial.IsPlaced(_nearest[index]))
            {
                _trial.Remove(_nearest[index]);
            }
        }
    }

    private long MomentOf(int call) =>
        _calls[call].Arrivals[_trial.IsPlaced(call) ? _trial.PlacementOf(call).Option : 0];

    /// <summary>Puts the calls back, and gives up as soon as the plan can no longer cost less than the limit.</summary>
    private void PlaceWaiting(double costLimit)
    {
        var waitingCount = 0;
        var possibleSaving = 0L;
        var order = _random.Next(OrderCount);
        for (var call = 0; call < _calls.Length; call++)
        {
            if (!_trial.IsPlaced(call) && (_current.IsPlaced(call) || _random.NextDouble() < RetryShare))
            {
                possibleSaving += LargestSaving(_calls[call]);
                _waiting[waitingCount] = call;
                _waitingKeys[waitingCount++] = OrderKey(_calls[call], order);
            }
        }

        Array.Sort(_waitingKeys, _waiting, 0, waitingCount);
        for (var index = 0; index < waitingCount && _trial.Cost - possibleSaving < costLimit; index++)
        {
            possibleSaving -= LargestSaving(_calls[_waiting[index]]);
            _trial.PlaceEarliest(_waiting[index], _random);
        }
    }

    private static long LargestSaving(CallOptions options) => options.LeftOutCost - options.Costs[0];

    private double OrderKey(CallOptions options, int order) => order switch
    {
        0 => _random.NextDouble(),
        1 => -options.Call.Priority + _random.NextDouble(),
        2 => options.Arrivals[0],
        _ => options.Stay / (double)options.Call.Priority,
    };
}
