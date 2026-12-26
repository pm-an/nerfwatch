namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over whole plans. Each round takes a few calls that meet around one moment out of the
/// plan and puts them back one by one at their earliest free slot, in a new order. The temperature falls and
/// starts again several times, because which calls are left out hardly changes once it is low.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int LeftOutMinutes = 4320;
    private const int LargestRemoval = 16;
    private const int RoundWork = 30;
    private const int Cycles = 15;
    private const double SkipChance = 0.08;
    private const double StartTemperature = 1000;
    private const double EndTemperature = 30;

    private readonly CallOptions[] _calls;
    private readonly DaySchedule _schedule;
    private readonly long _workLimit;
    private readonly Random _random;
    private readonly int[] _nearest;
    private readonly double[] _distances;
    private readonly int[] _open;
    private readonly int[] _order;
    private readonly double[] _ranks;
    private readonly double[] _leastCosts;
    private readonly int[] _previousOptions;
    private readonly int[] _previousBerths;
    private int _openCount;

    public DayPlanSearch(CallOptions[] calls, int berthCount, long workLimit, int seed)
    {
        _calls = calls;
        _schedule = new DaySchedule(calls, berthCount);
        _workLimit = workLimit;
        _random = new Random(seed);
        _nearest = new int[calls.Length];
        _distances = new double[calls.Length];
        _open = new int[calls.Length];
        _order = new int[calls.Length];
        _leastCosts = [.. Enumerable.Range(0, calls.Length).Select(call => Cost(call, calls[call].Arrivals.Length > 0 ? 0 : DaySchedule.LeftOut))];
        _ranks = new double[calls.Length];
        _previousOptions = new int[calls.Length];
        _previousBerths = new int[calls.Length];
    }

    /// <summary>For each call the chosen option and berth; the option is <see cref="DaySchedule.LeftOut"/> for a call that is not planned.</summary>
    public (int Option, int Berth)[] Run()
    {
        for (var call = 0; call < _calls.Length; call++)
        {
            _schedule.PlaceEarliest(call, _calls[call].Arrivals.Length, _random, 0);
        }

        var cost = Enumerable.Range(0, _calls.Length).Sum(call => Cost(call, _schedule.OptionOf(call)));
        var leastCost = _leastCosts.Sum();
        var bestCost = cost;
        var best = Snapshot();
        var work = 0L;
        for (var round = 1L; bestCost > leastCost && work < _workLimit; round++)
        {
            var allowed = cost - (Temperature((double)work / _workLimit) * Math.Log(1 - _random.NextDouble()));
            var changed = Rearrange(cost, allowed);
            work = _schedule.Work + (round * RoundWork);
            if (changed > allowed)
            {
                Undo();
                continue;
            }

            cost = changed;
            if (cost < bestCost)
            {
                bestCost = cost;
                best = Snapshot();
            }
        }

        return best;
    }

    private static double Temperature(double progress) =>
        StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress * Cycles % 1);

    private (int Option, int Berth)[] Snapshot() =>
        [.. Enumerable.Range(0, _calls.Length).Select(call => (_schedule.OptionOf(call), _schedule.BerthOf(call)))];

    private double Cost(int call, int option)
    {
        var options = _calls[call];
        var minutes = option == DaySchedule.LeftOut
            ? LeftOutMinutes
            : (double)(options.Arrivals[option] - options.Requested) / TimeSpan.TicksPerMinute;
        return options.Priority * minutes;
    }

    /// <summary>Returns the new cost of the plan. Gives up, with calls still open, once that must exceed what is allowed.</summary>
    private double Rearrange(double cost, double allowed)
    {
        SortByDistance(PickMoment());
        var removals = 1 + _random.Next(LargestRemoval);
        _openCount = 0;
        foreach (var call in _nearest)
        {
            var option = _schedule.OptionOf(call);
            if (option != DaySchedule.LeftOut && removals-- <= 0)
            {
                continue;
            }

            _previousOptions[_openCount] = option;
            _previousBerths[_openCount] = _schedule.BerthOf(call);
            _open[_openCount++] = call;
            cost += _leastCosts[call] - Cost(call, option);
            if (option != DaySchedule.LeftOut)
            {
                _schedule.Remove(call);
            }
        }

        return PlaceOpenCalls(cost, allowed);
    }

    /// <summary>A moment between the requested arrival and the departure of a random call.</summary>
    private long PickMoment()
    {
        var call = _random.Next(_calls.Length);
        var options = _calls[call];
        var option = _schedule.OptionOf(call);
        var end = option == DaySchedule.LeftOut ? options.Requested : options.Arrivals[option];
        return options.Requested + (long)(_random.NextDouble() * (end + options.Stay - options.Requested));
    }

    private void SortByDistance(long moment)
    {
        for (var call = 0; call < _calls.Length; call++)
        {
            var option = _schedule.OptionOf(call);
            _nearest[call] = call;
            _distances[call] = 0;
            if (option != DaySchedule.LeftOut)
            {
                var arrival = _calls[call].Arrivals[option];
                var distance = Math.Min(Math.Abs(arrival - moment), Math.Abs(arrival + _calls[call].Stay - moment));
                _distances[call] = distance * _random.NextDouble();
            }
        }

        Array.Sort(_distances, _nearest);
    }

    private double PlaceOpenCalls(double cost, double allowed)
    {
        var ranking = _random.Next(5);
        for (var index = 0; index < _openCount; index++)
        {
            _order[index] = _open[index];
            _ranks[index] = Rank(ranking, _calls[_open[index]], _previousOptions[index]);
        }

        Array.Sort(_ranks, _order, 0, _openCount);
        for (var index = 0; index < _openCount && cost <= allowed; index++)
        {
            var call = _order[index];
            _schedule.PlaceEarliest(call, AffordableOptions(call, allowed - cost + _leastCosts[call]), _random, SkipChance);
            cost += Cost(call, _schedule.OptionOf(call)) - _leastCosts[call];
        }

        return cost;
    }

    private double Rank(int ranking, CallOptions options, int previousOption)
    {
        var chance = _random.NextDouble();
        var previousArrival = previousOption == DaySchedule.LeftOut ? options.Requested : options.Arrivals[previousOption];
        return ranking switch
        {
            0 => chance,
            1 => -options.Priority * chance,
            2 => -options.Priority + chance,
            3 => previousArrival + (chance * TimeSpan.TicksPerHour * 4),
            _ => options.Requested + (chance * TimeSpan.TicksPerHour * 12),
        };
    }

    /// <summary>The number of options that cost no more than the amount.</summary>
    private int AffordableOptions(int call, double amount)
    {
        var options = _calls[call];
        return amount >= options.Priority * (double)LeftOutMinutes
            ? options.Arrivals.Length
            : options.FirstFrom(options.Requested + (long)(amount / options.Priority * TimeSpan.TicksPerMinute) + 1);
    }

    private void Undo()
    {
        for (var index = 0; index < _openCount; index++)
        {
            if (_schedule.OptionOf(_open[index]) != DaySchedule.LeftOut)
            {
                _schedule.Remove(_open[index]);
            }
        }

        for (var index = 0; index < _openCount; index++)
        {
            if (_previousOptions[index] != DaySchedule.LeftOut)
            {
                _schedule.Place(_open[index], _previousOptions[index], _previousBerths[index]);
            }
        }
    }
}
