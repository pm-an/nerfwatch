namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Ruin and recreate with simulated annealing: take a few related calls out of the plan, put them back one by
/// one at their earliest free slot in a new order, and keep the result when it is cheap enough.
/// The effort is a fixed amount of work and the random seed is fixed, so the same input gives the same plan.
/// </summary>
internal sealed class DaySearch
{
    private const int Seed = 1;
    private const long WorkBudget = 40_000_000;
    // A handful of calls does little work per step and needs few steps, so their number is limited too.
    private const int StepsPerCall = 10_000;
    private const double StartTemperature = 2000;
    private const double EndTemperature = 80;
    private const int LeftOutMinutes = 4320;
    private const int SmallestRuin = 2;
    private const int LargestRuin = 18;
    private const double SkipBerthChance = 0.05;

    private readonly Timetable _timetable;
    private readonly Candidate[] _candidates;
    private readonly Random _random = new(Seed);
    // The calls that fit somewhere on an empty board; the others can never be planned.
    private readonly int[] _movable;
    private readonly int[] _pool;
    private readonly double[] _keys;
    private readonly Placement[] _before;

    public DaySearch(Timetable timetable, Candidate[] candidates)
    {
        _timetable = timetable;
        _candidates = candidates;
        _movable = [.. Enumerable.Range(0, candidates.Length).Where(call => candidates[call].Options.Length > 0)];
        _pool = new int[_movable.Length];
        _keys = new double[_movable.Length];
        _before = new Placement[candidates.Length];
    }

    /// <summary>The cheapest placements found, one for each candidate.</summary>
    public Placement[] Run()
    {
        foreach (var call in _movable.OrderBy(call => _candidates[call].Visit.RequestedArrival))
        {
            Insert(call, 0);
        }

        var best = Snapshot();
        var cost = Cost();
        var bestCost = cost;
        var start = _timetable.Work;
        var leastCost = LeastCost();
        var steps = StepsPerCall * _movable.Length;
        for (var step = 0; step < steps && bestCost > leastCost && _timetable.Work - start < WorkBudget; step++)
        {
            var progress = (double)(_timetable.Work - start) / WorkBudget;
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            var allowed = cost - (temperature * Math.Log(1 - _random.NextDouble()));
            Snapshot(_before);
            Recreate(Ruin());
            var changed = Cost();
            if (changed > allowed)
            {
                Restore(_before);
                continue;
            }

            cost = changed;
            if (cost < bestCost)
            {
                bestCost = cost;
                Snapshot(best);
            }
        }

        return best;
    }

    private long LeastCost() =>
        _candidates.Where(candidate => candidate.Options.Length == 0).Sum(candidate => (long)candidate.Priority * LeftOutMinutes);

    private long Cost()
    {
        long cost = 0;
        for (var call = 0; call < _candidates.Length; call++)
        {
            var placement = _timetable[call];
            var minutes = placement.IsPlanned ? placement.Offset * Offsets.StepMinutes : LeftOutMinutes;
            cost += (long)_candidates[call].Priority * minutes;
        }

        return cost;
    }

    private Placement[] Snapshot()
    {
        var placements = new Placement[_candidates.Length];
        Snapshot(placements);
        return placements;
    }

    private void Snapshot(Placement[] into)
    {
        for (var call = 0; call < into.Length; call++)
        {
            into[call] = _timetable[call];
        }
    }

    private void Restore(Placement[] placements)
    {
        foreach (var call in _movable)
        {
            if (_timetable[call] == placements[call])
            {
                continue;
            }

            if (_timetable[call].IsPlanned)
            {
                _timetable.Remove(call);
            }

            if (placements[call].IsPlanned)
            {
                _timetable.Place(call, placements[call]);
            }
        }
    }

    /// <summary>Removes some calls and returns how many are now in the pool, the left out ones included.</summary>
    private int Ruin()
    {
        var count = 0;
        foreach (var call in _movable)
        {
            if (!_timetable[call].IsPlanned)
            {
                _pool[count++] = call;
            }
        }

        var target = Math.Min(_movable.Length, count + _random.Next(SmallestRuin, LargestRuin + 1));
        var seed = _movable[_random.Next(_movable.Length)];
        var anchor = ArrivalMinute(seed) + (_random.Next(2) == 0 ? 0 : _candidates[seed].Visit.Stay.TotalMinutes);
        var strategy = _random.Next(4);
        var planned = 0;
        foreach (var call in _movable)
        {
            if (_timetable[call].IsPlanned)
            {
                _pool[count + planned] = call;
                _keys[count + planned++] = Relatedness(call, seed, anchor, strategy);
            }
        }

        Array.Sort(_keys, _pool, count, planned);
        for (var index = count; index < target; index++)
        {
            _timetable.Remove(_pool[index]);
        }

        return Math.Max(count, target);
    }

    /// <summary>Lower is removed first: near the anchor in time, on the seed's berth, or by chance.</summary>
    private double Relatedness(int call, int seed, double anchor, int strategy)
    {
        const double Spread = 240;
        const double OtherBerth = 100_000;
        if (strategy == 0)
        {
            return _random.NextDouble();
        }

        var arrival = ArrivalMinute(call);
        var departure = arrival + _candidates[call].Visit.Stay.TotalMinutes;
        var distance = Math.Min(Math.Abs(arrival - anchor), Math.Abs(departure - anchor)) + (_random.NextDouble() * Spread);
        var sameBerth = _timetable[call].Berth == _timetable[seed].Berth;
        return strategy == 1 && !sameBerth ? distance + OtherBerth : distance;
    }

    private double ArrivalMinute(int call) =>
        ((double)_candidates[call].Visit.RequestedArrival.UtcTicks / TimeSpan.TicksPerMinute)
        + (Math.Max(0, _timetable[call].Offset) * Offsets.StepMinutes);

    private void Recreate(int count)
    {
        var order = _random.Next(4);
        for (var index = 0; index < count; index++)
        {
            _keys[index] = InsertionKey(_pool[index], order);
        }

        Array.Sort(_keys, _pool, 0, count);
        for (var index = 0; index < count; index++)
        {
            Insert(_pool[index], SkipBerthChance);
        }
    }

    private double InsertionKey(int call, int order)
    {
        const double Jitter = 360;
        var candidate = _candidates[call];
        var chance = _random.NextDouble();
        var requested = (double)candidate.Visit.RequestedArrival.UtcTicks / TimeSpan.TicksPerMinute;
        return order switch
        {
            0 => chance,
            1 => -candidate.Priority - (chance * 2),
            2 => requested + (chance * Jitter),
            _ => -candidate.Priority * (0.5 + chance) / (candidate.Visit.Stay.TotalMinutes + Jitter),
        };
    }

    /// <summary>Plans the call at its earliest free slot, if there is one. Ties between berths are drawn.</summary>
    private void Insert(int call, double skipChance)
    {
        _timetable.Block(call);
        var chosen = Placement.None;
        var ties = 0;
        foreach (var option in _candidates[call].Options)
        {
            var offset = _timetable.FirstFree(option);
            if (offset < 0 || (skipChance > 0 && _random.NextDouble() < skipChance))
            {
                continue;
            }

            if (!chosen.IsPlanned || offset < chosen.Offset)
            {
                chosen = new Placement(option.Berth, offset);
                ties = 1;
            }
            else if (offset == chosen.Offset && _random.Next(++ties) == 0)
            {
                chosen = new Placement(option.Berth, offset);
            }
        }

        if (chosen.IsPlanned)
        {
            _timetable.Place(call, chosen);
        }
    }
}
