namespace SlackWater.Domain.Planning;

/// <summary>
/// Large neighbourhood search with simulated annealing: take a few ships out of the schedule, put them and the ships
/// without a place back in another order, and keep the result when it is cheaper or not much dearer.
/// </summary>
internal sealed class DaySearch
{
    private const long WorkBudget = 18_000_000;
    private const int MostRounds = 500_000;
    private const int MostRemoved = 14;
    private const int NoiseSteps = 36;
    private const double StartTemperature = 600;
    private const double EndTemperature = 100;

    private readonly Candidate[] _candidates;
    private readonly int[] _placeable;
    private readonly long _lowestCost;
    private readonly SeededRandom _random = new();
    private readonly Schedule _current;
    private readonly Schedule _trial;
    private readonly Schedule _best;
    private readonly int[] _order;
    private readonly double[] _keys;

    public DaySearch(Candidate[] candidates, int berths)
    {
        _candidates = candidates;
        _placeable = [.. Enumerable.Range(0, candidates.Length).Where(call => candidates[call].EarliestStep >= 0)];
        var pairs = new PairOffsets(candidates);
        _current = new Schedule(pairs, candidates, berths);
        _trial = new Schedule(pairs, candidates, berths);
        _best = new Schedule(pairs, candidates, berths);
        _order = new int[candidates.Length];
        _keys = new double[candidates.Length];
        _lowestCost = Enumerable.Range(0, candidates.Length).Sum(call => _current.CostOf(call, candidates[call].EarliestStep));
    }

    public IReadOnlyList<Placement> Run()
    {
        InsertInRequestedOrder();
        for (var round = 0; round < MostRounds && _best.Cost > _lowestCost && _trial.Work < WorkBudget; round++)
        {
            var progress = Math.Max((double)round / MostRounds, (double)_trial.Work / WorkBudget);
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            _trial.CopyFrom(_current);
            Rebuild();
            if (_trial.Cost - _current.Cost <= -temperature * Math.Log(_random.Fraction()))
            {
                _current.CopyFrom(_trial);
                if (_current.Cost < _best.Cost)
                {
                    _best.CopyFrom(_current);
                }
            }
        }

        return _best.Placements;
    }

    private void InsertInRequestedOrder()
    {
        _current.LeaveAllOut();
        foreach (var call in _placeable.OrderBy(call => _candidates[call].Requested).ThenByDescending(call => _candidates[call].Call.Priority))
        {
            _current.Insert(call, _random, noise: 0);
        }

        _best.CopyFrom(_current);
    }

    private void Rebuild()
    {
        var first = RemoveSome();
        var count = 0;
        foreach (var call in _placeable)
        {
            if (!_trial.Placements[call].IsPlaced && call != first)
            {
                _order[count++] = call;
            }
        }

        Sort(count);
        var noise = _random.Below(4) == 0 ? NoiseSteps : 0;
        if (first >= 0)
        {
            _trial.Insert(first, _random, noise);
        }

        for (var index = 0; index < count; index++)
        {
            _trial.Insert(_order[index], _random, noise);
        }
    }

    /// <summary>Takes ships out and returns the one that should go back first, or -1.</summary>
    private int RemoveSome()
    {
        var seed = _placeable[_random.Below(_placeable.Length)];
        var count = Math.Min(1 + _random.Below(MostRemoved), _placeable.Length);
        if (_random.Below(3) == 0)
        {
            for (var removed = 0; removed < count; removed++)
            {
                _trial.Remove(_placeable[_random.Below(_placeable.Length)]);
            }
        }
        else
        {
            RemoveNear(seed, count);
        }

        _trial.Remove(seed);
        return _random.Below(2) == 0 ? seed : -1;
    }

    /// <summary>Takes out the ships whose time at the quay is closest to what the seed ship would like.</summary>
    private void RemoveNear(int seed, int count)
    {
        var wanted = _candidates[seed].Requested + (_random.Below(ArrivalSteps.Count / 4) * ArrivalSteps.Length);
        var near = 0;
        foreach (var call in _placeable)
        {
            var placement = _trial.Placements[call];
            if (placement.IsPlaced)
            {
                var arrival = _candidates[call].Requested + (placement.Step * ArrivalSteps.Length);
                var distance = Math.Min(Math.Abs(arrival - wanted), Math.Abs(arrival + _candidates[call].Stay - wanted));
                _order[near] = call;
                _keys[near++] = distance * (0.5 + _random.Fraction());
            }
        }

        Array.Sort(_keys, _order, 0, near);
        for (var index = 0; index < Math.Min(count, near); index++)
        {
            _trial.Remove(_order[index]);
        }
    }

    private void Sort(int count)
    {
        var rule = _random.Below(3);
        for (var index = 0; index < count; index++)
        {
            var candidate = _candidates[_order[index]];
            _keys[index] = rule switch
            {
                0 => _random.Fraction(),
                1 => -candidate.Call.Priority * (0.5 + _random.Fraction()),
                _ => candidate.Requested + (_random.Fraction() * TimeSpan.TicksPerDay / 10),
            };
        }

        Array.Sort(_keys, _order, 0, count);
    }
}
