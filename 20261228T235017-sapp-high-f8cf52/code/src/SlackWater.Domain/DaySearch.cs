namespace SlackWater.Domain;

/// <summary>
/// Ruin and recreate with simulated annealing: take a few calls out of the plan, put them back
/// one by one as early as they fit, and keep the result when it is not much worse.
/// </summary>
internal sealed class DaySearch
{
    // Chosen so that a full run stays well inside the ten seconds a Debug build is allowed.
    private const long WorkBudget = 9_000_000;
    private const int StallPerSquaredCall = 400;
    private const int LargestRuin = 12;
    private const double FirstTemperature = 1500;
    private const double LastTemperature = 40;

    private readonly DayOption[] _options;
    private readonly int[] _demand;
    private readonly DaySchedule _schedule;
    private readonly Random _random = new(1);
    private readonly int[] _buffer;

    public DaySearch(DayOption[] options, int berthCount)
    {
        _options = options;
        _demand = [.. Enumerable.Range(0, berthCount).Select(berth => options.Count(option => option.Steps[berth] is not null))];
        _schedule = new DaySchedule(options, berthCount);
        _buffer = new int[options.Length];
    }

    /// <summary>The best found berth and step of every option.</summary>
    public (int[] Berth, int[] Step) Run()
    {
        foreach (var index in Enumerable.Range(0, _options.Length).OrderBy(index => _options[index].Start))
        {
            Insert(index);
        }

        var best = (Berth: (int[])_schedule.Berth.Clone(), Step: (int[])_schedule.Step.Clone());
        var bestCost = _schedule.Cost;
        var lowestPossible = _options.Sum(option => (long)option.Call.Priority * option.EarliestStep * ArrivalSteps.Minutes);
        var patience = StallPerSquaredCall * _options.Length * _options.Length;
        var stalled = 0;
        while (bestCost > lowestPossible && stalled < patience && _schedule.Work < WorkBudget)
        {
            Iterate(Temperature());
            stalled++;
            if (_schedule.Cost < bestCost)
            {
                bestCost = _schedule.Cost;
                _schedule.Berth.CopyTo(best.Berth, 0);
                _schedule.Step.CopyTo(best.Step, 0);
                stalled = 0;
            }
        }

        return best;
    }

    private double Temperature() =>
        FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, (double)_schedule.Work / WorkBudget);

    private void Iterate(double temperature)
    {
        var before = _schedule.Cost;
        var removed = ChooseRuin();
        var places = Array.ConvertAll(removed, index => (Index: index, Berth: _schedule.Berth[index], Step: _schedule.Step[index]));
        foreach (var index in removed)
        {
            _schedule.Remove(index);
        }

        var queue = Where(placed: false);
        Order(queue);
        foreach (var index in queue)
        {
            Insert(index);
        }

        if (_schedule.Cost - before <= -temperature * Math.Log(1 - _random.NextDouble()))
        {
            return;
        }

        foreach (var index in queue)
        {
            if (_schedule.Step[index] != DaySchedule.Unplaced)
            {
                _schedule.Remove(index);
            }
        }

        foreach (var place in places)
        {
            _schedule.Place(place.Index, place.Berth, place.Step);
        }
    }

    private int[] Where(bool placed)
    {
        var found = 0;
        for (var index = 0; index < _options.Length; index++)
        {
            if ((_schedule.Step[index] != DaySchedule.Unplaced) == placed)
            {
                _buffer[found++] = index;
            }
        }

        return _buffer.AsSpan(0, found).ToArray();
    }

    // Calls near each other in time are the ones that can trade places.
    private int[] ChooseRuin()
    {
        var placed = Where(placed: true);
        var count = Math.Min(placed.Length, _random.Next(2, LargestRuin + 1));
        var centre = _random.Next(_options.Length);
        var time = _schedule.Step[centre] == DaySchedule.Unplaced
            ? _options[centre].Start + _random.Next(ArrivalSteps.Count)
            : _schedule.Arrival(centre);
        var spread = _random.Next(4) == 0 ? 10_000 : 300;
        SortBy(placed, index => Math.Abs(_schedule.Arrival(index) - time) + (_random.NextDouble() * spread));
        return placed[..count];
    }

    private void Order(int[] queue)
    {
        var rule = _random.Next(6);
        SortBy(queue, index =>
        {
            var option = _options[index];
            var noise = _random.NextDouble();
            return rule switch
            {
                0 => noise,
                1 => noise - option.Call.Priority,
                2 => option.Start + (noise * 240),
                3 => (option.Stay + 120) * (0.5 + noise) / option.Call.Priority,
                4 => option.Start - (option.Call.Priority * 180) + (noise * 360),
                _ => option.Choices + (noise * 100),
            };
        });
    }

    private static void SortBy(int[] indexes, Func<int, double> key)
    {
        var keys = new double[indexes.Length];
        for (var i = 0; i < indexes.Length; i++)
        {
            keys[i] = key(indexes[i]);
        }

        Array.Sort(keys, indexes);
    }

    // Waiting an hour now and then leaves an opening for a call that cannot wait.
    private int Later(int index, int berth, int step)
    {
        var later = _schedule.Earliest(index, berth, ArrivalSteps.Count, step + (60 / ArrivalSteps.Minutes));
        return later < 0 ? step : later;
    }

    private void Insert(int index)
    {
        var bestStep = ArrivalSteps.Count;
        var bestBerth = 0;
        var ties = 0;
        for (var berth = 0; berth < _demand.Length; berth++)
        {
            var step = _schedule.Earliest(index, berth, Math.Min(bestStep + 1, ArrivalSteps.Count));
            if (step < 0)
            {
                continue;
            }

            // Between equally early berths, take the one fewer calls could use.
            var better = step < bestStep || _demand[berth] < _demand[bestBerth];
            ties = better ? 1 : ties + 1;
            if (better || (_demand[berth] == _demand[bestBerth] && _random.Next(ties) == 0))
            {
                bestStep = step;
                bestBerth = berth;
            }
        }

        if (bestStep <= ArrivalSteps.Last)
        {
            _schedule.Place(index, bestBerth, _random.Next(50) == 0 ? Later(index, bestBerth, bestStep) : bestStep);
        }
    }
}
