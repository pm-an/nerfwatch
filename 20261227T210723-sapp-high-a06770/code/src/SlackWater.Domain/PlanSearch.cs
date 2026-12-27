namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over day plans: take some stays out, put them back in another order, and keep
/// the result when it is cheaper, or now and then when it is not. Seeded and bounded by work done,
/// so that the same input always gives the same plan.
/// </summary>
internal sealed class PlanSearch
{
    private const int Seed = 20270301;
    private const long WorkLimit = 28_000_000;
    private const int IterationLimit = 900_000;
    private const int PatienceBeforeReturn = 5_000;
    private const double StartTemperature = 1500;
    private const double EndTemperature = 80;
    private const int LargestRuin = 12;

    private readonly DayJob[] _jobs;
    private readonly int _berths;
    private readonly Random _random = new(Seed);
    private readonly Schedule _current;
    private readonly Schedule _previous;
    private readonly Schedule _best;
    private readonly List<int> _pending = [];
    private readonly double[] _keys;

    public PlanSearch(DayJob[] jobs, int berths)
    {
        _jobs = jobs;
        _berths = berths;
        _current = new(jobs, berths);
        _previous = new(jobs, berths);
        _best = new(jobs, berths);
        _keys = new double[jobs.Length];
    }

    public Schedule Run()
    {
        CollectUnplaced();
        Recreate(Order.Requested);
        _current.CopyTo(_best);
        var currentCost = _current.Cost();
        var bestCost = currentCost;
        var idle = 0;
        for (var i = 0; i < IterationLimit && _current.Work < WorkLimit && bestCost > 0; i++)
        {
            if (++idle > PatienceBeforeReturn)
            {
                _best.CopyTo(_current);
                (currentCost, idle) = (bestCost, 0);
            }

            _current.CopyTo(_previous);
            Change();
            var cost = _current.Cost();
            var progress = Math.Max((double)_current.Work / WorkLimit, (double)i / IterationLimit);
            if (!Accepts(cost - currentCost, progress))
            {
                _previous.CopyTo(_current);
                continue;
            }

            currentCost = cost;
            if (cost < bestCost)
            {
                (bestCost, idle) = (cost, 0);
                _current.CopyTo(_best);
            }
        }

        return _best;
    }

    /// <summary>Always a plan that costs no more, and a dearer one less often as the search goes on.</summary>
    private bool Accepts(long extraCost, double progress)
    {
        var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
        return extraCost <= -temperature * Math.Log(1 - _random.NextDouble());
    }

    private void Change()
    {
        _pending.Clear();
        var kind = _random.Next(100);
        if (kind < 45)
        {
            Force();
        }
        else if (kind < 85)
        {
            RuinNear(_random.Next(_jobs.Length), 2 + _random.Next(LargestRuin - 1));
        }
        else
        {
            RuinAnywhere(1 + _random.Next(LargestRuin));
        }

        CollectUnplaced();
        Recreate((Order)_random.Next((int)Order.Count));
    }

    /// <summary>Gives one call a chosen, earlier slot and takes out whatever is in its way.</summary>
    private void Force()
    {
        var job = _random.Next(_jobs.Length);
        var berth = _random.Next(_berths);
        var limit = _current.Berth[job] < 0 ? DayJob.Words * 64 : _current.Step[job];
        var step = limit == 0 ? -1 : OpenStepFrom(_jobs[job], berth, _random.Next(limit));
        if (step < 0)
        {
            RuinNear(job, 2 + _random.Next(3));
            return;
        }

        _current.Remove(job);
        for (var other = 0; other < _jobs.Length; other++)
        {
            if (_current.Berth[other] >= 0 && _current.Conflicts(job, berth, step, other))
            {
                _current.Remove(other);
            }
        }

        _current.Place(job, berth, step);
    }

    private static int OpenStepFrom(DayJob job, int berth, int from)
    {
        for (var step = from; step < DayJob.Words * 64; step++)
        {
            if ((job.Open[(berth * DayJob.Words) + (step / 64)] & (1UL << (step % 64))) != 0)
            {
                return step;
            }
        }

        return -1;
    }

    /// <summary>Takes out the stays that are closest in time to a moment around one call.</summary>
    private void RuinNear(int job, int count)
    {
        var centre = _jobs[job].Requested + (long)(_random.NextDouble() * TimeSpan.FromHours(24).Ticks);
        for (var taken = 0; taken < count; taken++)
        {
            var (closest, distance) = (-1, long.MaxValue);
            for (var other = 0; other < _jobs.Length; other++)
            {
                if (_current.Berth[other] < 0)
                {
                    continue;
                }

                var away = Math.Abs(_jobs[other].ArrivalAt(_current.Step[other]) + (_jobs[other].Stay / 2) - centre);
                if (away < distance)
                {
                    (closest, distance) = (other, away);
                }
            }

            if (closest < 0)
            {
                return;
            }

            _current.Remove(closest);
        }
    }

    private void RuinAnywhere(int count)
    {
        for (var taken = 0; taken < count; taken++)
        {
            _current.Remove(_random.Next(_jobs.Length));
        }
    }

    private void CollectUnplaced()
    {
        _pending.Clear();
        for (var job = 0; job < _jobs.Length; job++)
        {
            if (_current.Berth[job] < 0)
            {
                _pending.Add(job);
            }
        }
    }

    private void Recreate(Order order)
    {
        foreach (var job in _pending)
        {
            var data = _jobs[job];
            _keys[job] = order switch
            {
                Order.Requested => data.Requested + (_random.NextDouble() * TimeSpan.TicksPerHour),
                Order.Priority => -data.Call.Priority + _random.NextDouble(),
                Order.Weight => -data.Call.Priority * (0.5 + _random.NextDouble()) / (data.Stay + (2.0 * data.Segments[0].Transit) + 1),
                _ => _random.NextDouble(),
            };
        }

        _pending.Sort((left, right) => _keys[left].CompareTo(_keys[right]));
        foreach (var job in _pending)
        {
            var skipped = _random.Next(20) == 0 ? _random.Next(_berths) : -1;
            var first = _random.Next(3) == 0 ? _random.Next(_berths) : 0;
            _current.Insert(job, first, skipped);
        }
    }

    private enum Order
    {
        Requested,
        Priority,
        Weight,
        Random,
        Count,
    }
}
