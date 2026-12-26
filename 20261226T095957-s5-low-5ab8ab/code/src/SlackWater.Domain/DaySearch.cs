namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing. Each round takes a few calls out, puts them back one by one at their first free slot,
/// and keeps the result when it costs less, or little enough more for the current temperature.
/// The budget counts work instead of time, so the same input always gives the same plan.
/// </summary>
internal sealed class DaySearch
{
    /// <summary>Takes about half of the ten seconds a plan may cost in a Debug build.</summary>
    private const long EffortLimit = 28_000_000;
    private const int Seed = 1;
    private const double StartTemperature = 1;
    private const double EndTemperature = 0.1;
    private const double ForcedShare = 0.6;
    private const double LaterSlotChance = 0.03;
    private const double OtherBerthChance = 0.1;
    private const int RoundEffort = 10;
    private const int MostRemovedNearby = 12;
    private const int MostStepsEarlier = 24;

    private readonly CallOptions[] _calls;
    private readonly DaySchedule _schedule;
    private readonly int _berthCount;
    private readonly Random _random = new(Seed);
    private readonly int[] _removed;
    private readonly Placement[] _before;
    private readonly int[] _order;
    private readonly double[] _keys;
    private readonly Placement[] _best;
    private int _removedCount;
    private long _cost;
    private long _bestCost;
    private long _roundEffort;

    public DaySearch(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _berthCount = berthCount;
        _schedule = new DaySchedule(calls, berthCount);
        _removed = new int[calls.Length];
        _before = new Placement[calls.Length];
        _order = new int[calls.Length];
        _keys = new double[calls.Length];
        _best = new Placement[calls.Length];
        Array.Fill(_best, Placement.LeftOut);
        _cost = calls.Sum(call => call.LeftOutCost);
        _bestCost = _cost;
    }

    private long Effort => _schedule.Effort + _roundEffort;

    /// <summary>The cheapest placement found for each call, in the order of the calls.</summary>
    public Placement[] Run()
    {
        for (var call = 0; call < _calls.Length; call++)
        {
            Remove(call);
        }

        PutBack(0, _bestCost);
        KeepIfBest();
        var lowestCost = _calls.Sum(call => call.Costs[0]);
        while (_bestCost > lowestCost && Effort < EffortLimit)
        {
            Round(Temperature((double)Effort / EffortLimit));
        }

        return _best;
    }

    /// <summary>Relative to the average cost of a call, because harbours differ widely in how crowded they are.</summary>
    private double Temperature(double progress) =>
        StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress) * _bestCost / _calls.Length;

    private void Round(double temperature)
    {
        var costBefore = _cost;
        var costLimit = _cost - (long)(temperature * Math.Log(1 - _random.NextDouble()));
        _removedCount = 0;
        var forced = _random.NextDouble() < ForcedShare ? ForceEarlier(_random.Next(_calls.Length)) : 0;
        if (forced == 0)
        {
            RemoveNearby(_random.Next(_calls.Length));
        }

        _roundEffort += RoundEffort + _removedCount;
        if (PutBack(forced, costLimit))
        {
            KeepIfBest();
        }
        else
        {
            Undo();
            _cost = costBefore;
        }
    }

    /// <summary>Gives a call a random earlier slot and removes the calls in its way. Returns how many calls it placed.</summary>
    private int ForceEarlier(int call)
    {
        var options = _calls[call];
        var earlier = _schedule[call].IsLeftOut ? options.Arrivals.Length : _schedule[call].Option;
        if (earlier == 0)
        {
            return 0;
        }

        var option = _random.Next(earlier);
        var berths = options.Berths[option];
        var slot = new Placement(option, berths[_random.Next(berths.Length)]);
        Remove(call);
        for (var other = 0; other < _calls.Length; other++)
        {
            if (!_schedule[other].IsLeftOut && _schedule.Conflicts(call, slot, other))
            {
                Remove(other);
            }
        }

        // The room just made may start earlier than the slot that was drawn.
        var from = Math.Max(0, option - _random.Next(MostStepsEarlier));
        Place(call, _schedule.FindFirst(call, from, long.MaxValue, 0));
        return 1;
    }

    /// <summary>Removes a call and some that move at about the time it waits or leaves.</summary>
    private void RemoveNearby(int call)
    {
        var options = _calls[call];
        var moment = options.Requested + ((_schedule.Arrival(call) - options.Requested) * _random.NextDouble());
        if (_random.Next(2) == 0)
        {
            moment += options.Stay;
        }

        for (var other = 0; other < _calls.Length; other++)
        {
            var arrival = _schedule.Arrival(other);
            var distance = Math.Min(Math.Abs(arrival - moment), Math.Abs(arrival + _calls[other].Stay - moment));
            _order[other] = other;
            _keys[other] = other == call ? -1 : distance * (0.3 + _random.NextDouble());
        }

        Array.Sort(_keys, _order);
        var count = Math.Min(_calls.Length, 1 + _random.Next(MostRemovedNearby));
        for (var index = 0; index < count; index++)
        {
            Remove(_order[index]);
        }
    }

    /// <summary>Places the removed calls from an index onwards. False, with some not placed, once the limit cannot be met.</summary>
    private bool PutBack(int from, long costLimit)
    {
        ShuffleOrder(from);

        // No call can cost less than its first option, so that much is set aside for the calls still to come.
        var room = costLimit;
        for (var index = from; index < _removedCount; index++)
        {
            room -= _calls[_order[index]].Costs[0];
        }

        for (var index = from; index < _removedCount && _cost <= room; index++)
        {
            var call = _order[index];
            room += _calls[call].Costs[0];
            Place(call, FindSlot(call, room - _cost));
        }

        return _cost <= room;
    }

    private Placement FindSlot(int call, long maxCost)
    {
        var berthOffset = _random.NextDouble() < OtherBerthChance ? _random.Next(_berthCount) : 0;
        var slot = _schedule.FindFirst(call, 0, maxCost, berthOffset);
        while (!slot.IsLeftOut && _random.NextDouble() < LaterSlotChance)
        {
            var later = _schedule.FindFirst(call, slot.Option + 1, maxCost, berthOffset);
            if (later.IsLeftOut)
            {
                break;
            }

            slot = later;
        }

        return slot;
    }

    /// <summary>Orders the removed calls by one of four rules, drawn at random.</summary>
    private void ShuffleOrder(int from)
    {
        var rule = _random.Next(4);
        for (var index = from; index < _removedCount; index++)
        {
            var call = _removed[index];
            var options = _calls[call];
            _order[index] = call;
            _keys[index] = rule switch
            {
                0 => _random.NextDouble(),
                1 => _random.NextDouble() - options.Priority,
                2 => options.Requested,
                _ => -options.Priority * (0.5 + _random.NextDouble()) / (options.Stay + 1),
            };
        }

        Array.Sort(_keys, _order, from, _removedCount - from);
    }

    private void Remove(int call)
    {
        _removed[_removedCount] = call;
        _before[_removedCount++] = _schedule[call];
        _cost -= _schedule.Cost(call);
        _schedule.Remove(call);
    }

    private void Place(int call, Placement placement)
    {
        _schedule.Place(call, placement);
        _cost += _schedule.Cost(call);
    }

    private void Undo()
    {
        for (var index = 0; index < _removedCount; index++)
        {
            _schedule.Remove(_removed[index]);
        }

        for (var index = 0; index < _removedCount; index++)
        {
            _schedule.Place(_removed[index], _before[index]);
        }
    }

    private void KeepIfBest()
    {
        if (_cost >= _bestCost)
        {
            return;
        }

        _bestCost = _cost;
        for (var call = 0; call < _calls.Length; call++)
        {
            _best[call] = _schedule[call];
        }
    }
}
