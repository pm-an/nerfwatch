namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing: take a few calls out of the plan, put them back in another order,
/// and keep the result when it is cheaper or, by chance, slightly dearer.
/// </summary>
internal sealed class DayAnnealing
{
    private const double DisplaceShare = 0.7;
    private const int DisplaceSamples = 12;
    private const int ClearedCalls = 6;
    private const int ClearedSamples = 4;

    private readonly DaySchedule _schedule;
    private readonly Random _random;
    private readonly int[] _highestSavings;
    private readonly int _lowestCost;
    private readonly int[] _touched;
    private readonly DayPlacement[] _before;
    private readonly int[] _order;
    private readonly double[] _orderKeys;
    private readonly int[] _conflicts;
    private int _touchedCount;

    public DayAnnealing(DaySchedule schedule, Random random)
    {
        _schedule = schedule;
        _random = random;
        _highestSavings = [.. Enumerable.Range(0, schedule.CallCount).Select(HighestSaving)];
        _lowestCost = schedule.Cost - _highestSavings.Sum();
        _touched = new int[schedule.CallCount];
        _before = new DayPlacement[schedule.CallCount];
        _order = new int[schedule.CallCount];
        _orderKeys = new double[schedule.CallCount];
        _conflicts = new int[schedule.CallCount];
    }

    /// <summary>Plans what is left out where it fits, then improves the schedule and returns the best plan seen.</summary>
    public DayPlan Improve(double hot, double cold, long work)
    {
        _touchedCount = 0;
        for (var call = 0; call < _schedule.CallCount; call++)
        {
            if (!_schedule.IsPlanned(call))
            {
                Touch(call);
            }
        }

        PutBack(double.MaxValue);
        var best = Snapshot();
        var start = _schedule.Work;
        for (var spent = 0L; spent < work && best.Cost > _lowestCost; spent = _schedule.Work - start)
        {
            var temperature = hot * Math.Pow(cold / hot, (double)spent / work);
            Change(_schedule.Cost - (temperature * Math.Log(1 - _random.NextDouble())));
            if (_schedule.Cost < best.Cost)
            {
                best = Snapshot();
            }
        }

        return best;
    }

    private int HighestSaving(int call) => Enumerable.Range(0, _schedule.BerthCount)
        .Select(berth => _schedule.NextOpen(call, berth, 0))
        .Where(placement => placement.IsPlanned)
        .Select(placement => _schedule.Priority(call) * (DaySchedule.LeftOutSteps - placement.Step))
        .DefaultIfEmpty()
        .Max();

    private DayPlan Snapshot()
    {
        var placements = new DayPlacement[_schedule.CallCount];
        for (var call = 0; call < placements.Length; call++)
        {
            placements[call] = _schedule.At(call);
        }

        return new DayPlan(placements, _schedule.Cost);
    }

    private void Change(double allowedCost)
    {
        _touchedCount = 0;
        if (_random.NextDouble() < DisplaceShare)
        {
            Displace();
        }
        else
        {
            ClearNeighbours();
        }

        PutBack(allowedCost);
        if (_schedule.Cost > allowedCost)
        {
            Undo();
        }
    }

    private void Touch(int call)
    {
        _before[_touchedCount] = _schedule.At(call);
        _touched[_touchedCount++] = call;
        _schedule.Remove(call);
    }

    private void Undo()
    {
        for (var index = 0; index < _touchedCount; index++)
        {
            _schedule.Remove(_touched[index]);
        }

        for (var index = 0; index < _touchedCount; index++)
        {
            if (_before[index].IsPlanned)
            {
                _schedule.Place(_touched[index], _before[index]);
            }
        }
    }

    /// <summary>Moves one call to the best of a few random placements and takes out the calls in its way.</summary>
    private void Displace()
    {
        var call = _random.Next(_schedule.CallCount);
        var current = _schedule.At(call);
        var end = current.Step > 0 && _random.Next(2) == 0 ? current.Step : DayOpenings.StepCount;
        Touch(call);
        var (best, bestCost) = (DayPlacement.LeftOut, double.MaxValue);
        for (var samples = _random.Next(DisplaceSamples); samples >= 0; samples--)
        {
            var placement = _schedule.NextOpen(call, _random.Next(_schedule.BerthCount), _random.Next(end));
            if (placement.IsPlanned && placement.Step != current.Step)
            {
                var cost = DisplacementCost(call, placement);
                (best, bestCost) = cost < bestCost ? (placement, cost) : (best, bestCost);
            }
        }

        if (best.IsPlanned)
        {
            _schedule.Place(call, best);
            for (var index = _schedule.FindConflicts(call, _conflicts) - 1; index >= 0; index--)
            {
                Touch(_conflicts[index]);
            }
        }
    }

    private double DisplacementCost(int call, DayPlacement placement)
    {
        _schedule.Place(call, placement);
        var cost = (double)_schedule.Priority(call) * placement.Step;
        for (var index = _schedule.FindConflicts(call, _conflicts) - 1; index >= 0; index--)
        {
            cost += _schedule.Saving(_conflicts[index]) * _random.NextDouble();
        }

        _schedule.Remove(call);
        return cost;
    }

    /// <summary>Takes out a random call and some that arrive at about the same time.</summary>
    private void ClearNeighbours()
    {
        var centre = _random.Next(_schedule.CallCount);
        var arrival = _schedule.ArrivalStep(centre);
        Touch(centre);
        for (var neighbours = _random.Next(ClearedCalls); neighbours > 0; neighbours--)
        {
            var (nearest, distance) = (-1, int.MaxValue);
            for (var sample = 0; sample < ClearedSamples; sample++)
            {
                var call = _random.Next(_schedule.CallCount);
                var callDistance = Math.Abs(_schedule.ArrivalStep(call) - arrival);
                if (callDistance < distance && Array.IndexOf(_touched, call, 0, _touchedCount) < 0)
                {
                    (nearest, distance) = (call, callDistance);
                }
            }

            if (nearest >= 0)
            {
                Touch(nearest);
            }
        }
    }

    /// <summary>Plans the touched calls again in random order; gives up once the allowed cost is out of reach.</summary>
    private void PutBack(double allowedCost)
    {
        var byPriority = _random.Next(2) == 0;
        var (count, hope) = (0, 0);
        for (var index = 0; index < _touchedCount; index++)
        {
            var call = _touched[index];
            if (!_schedule.IsPlanned(call))
            {
                _order[count] = call;
                _orderKeys[count++] = _random.NextDouble() / (byPriority ? _schedule.Priority(call) : 1);
                hope += _highestSavings[call];
            }
        }

        Array.Sort(_orderKeys, _order, 0, count);
        for (var index = 0; index < count && _schedule.Cost - hope <= allowedCost; index++)
        {
            var call = _order[index];
            hope -= _highestSavings[call];
            var spare = DaySchedule.LeftOutSteps - ((_schedule.Cost - hope - allowedCost) / _schedule.Priority(call));
            var placement = _schedule.FirstFree(call, (int)Math.Min(spare, DayOpenings.StepCount - 1));
            if (placement.IsPlanned)
            {
                _schedule.Place(call, placement);
            }
        }
    }
}
