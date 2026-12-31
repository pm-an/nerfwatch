namespace SlackWater.Domain;

/// <summary>
/// Searches for a cheap day plan by taking a few calls out of the plan and putting them back in
/// another order, keeping the result by simulated annealing. It is bounded by counted work and
/// seeded, so that the same harbour always gives the same plan.
/// </summary>
internal sealed class DaySearch
{
    private const long WorkBudget = 9_000_000;
    private const int RoundsPerCandidate = 6_000;
    private const int LargestRemoval = 13;
    private const double StartTemperature = 300;
    private const double EndTemperature = 25;
    private const double DetourChance = 0.08;
    private const int Seed = 20270301;

    private readonly DayCandidate[] _candidates;
    private readonly DaySchedule _schedule;
    private readonly Random _random = new(Seed);
    private readonly int[] _order;
    private readonly double[] _keys;

    public DaySearch(DayCandidate[] candidates, int berths)
    {
        _candidates = candidates;
        _schedule = new DaySchedule(candidates, berths);
        _order = [.. Enumerable.Range(0, candidates.Length)];
        _keys = new double[candidates.Length];
    }

    public Placement[] Run()
    {
        var best = new Placement[_candidates.Length];
        var current = new Placement[_candidates.Length];
        PlaceFirstPlan();
        _schedule.CopyTo(best);
        var bestCost = _schedule.Cost;
        var lowerBound = _candidates.Sum(candidate =>
            candidate.Earliest < 0 ? candidate.CostOfLeavingOut : candidate.CostOfDelay(candidate.Earliest));
        var rounds = (long)RoundsPerCandidate * _candidates.Length;

        for (var round = 0L; round < rounds && bestCost > lowerBound && _schedule.Work < WorkBudget; round++)
        {
            var currentCost = _schedule.Cost;
            _schedule.CopyTo(current);
            Rebuild();
            var progress = Math.Max((double)_schedule.Work / WorkBudget, (double)round / rounds);
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            if (_schedule.Cost > currentCost - (temperature * Math.Log(1 - _random.NextDouble())))
            {
                _schedule.Restore(current, currentCost);
            }
            else if (_schedule.Cost < bestCost)
            {
                bestCost = _schedule.Cost;
                _schedule.CopyTo(best);
            }
        }

        return best;
    }

    /// <summary>One by one in the order of requested arrival, each at its earliest slot.</summary>
    private void PlaceFirstPlan()
    {
        foreach (var index in _order)
        {
            _schedule.Place(index, _random, detourChance: 0);
        }
    }

    private void Rebuild()
    {
        var count = Math.Min(_candidates.Length, 2 + _random.Next(LargestRemoval - 1));
        SelectRemoval();

        // Calls without a place are tried again in every round, together with those taken out.
        var length = count;
        for (var i = count; i < _order.Length; i++)
        {
            if (!_schedule[_order[i]].IsPlaced && _candidates[_order[i]].Earliest >= 0)
            {
                (_order[length], _order[i]) = (_order[i], _order[length]);
                length++;
            }
        }

        for (var i = 0; i < length; i++)
        {
            _schedule.Remove(_order[i]);
        }

        SortForInsertion(length);
        for (var i = 0; i < length; i++)
        {
            _schedule.Place(_order[i], _random, DetourChance);
        }
    }

    /// <summary>Moves the calls to take out to the front: those near one moment, or any.</summary>
    private void SelectRemoval()
    {
        var nearOneMoment = _random.Next(4) != 0;
        var moment = ArrivalOf(_random.Next(_candidates.Length));
        var spread = TimeSpan.FromHours(14).Ticks;
        for (var i = 0; i < _order.Length; i++)
        {
            var noise = _random.NextDouble();
            var index = _order[i];
            _keys[i] = nearOneMoment ? Math.Abs(ArrivalOf(index) - moment) + (noise * spread) : noise;
        }

        Array.Sort(_keys, _order);
    }

    private long ArrivalOf(int index)
    {
        var placement = _schedule[index];
        return placement.IsPlaced ? placement.Passage.Stay.Start : _candidates[index].Requested;
    }

    private void SortForInsertion(int length)
    {
        var strategy = _random.Next(4);
        var noiseTicks = TimeSpan.FromHours(12).Ticks;
        for (var i = 0; i < length; i++)
        {
            var candidate = _candidates[_order[i]];
            var noise = _random.NextDouble();
            _keys[i] = strategy switch
            {
                0 => -candidate.Priority + noise,
                1 => -candidate.Priority * noise,
                2 => candidate.Requested + (noise * noiseTicks),
                _ => noise,
            };
        }

        Array.Sort(_keys, _order, 0, length);
    }
}
