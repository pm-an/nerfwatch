namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Ruin and recreate with simulated annealing: take a few related calls out of the plan, put them back
/// one by one at their earliest free slot, and keep the result when it is not much worse.
/// </summary>
internal sealed class LargeNeighbourhoodSearch
{
    private const long Budget = 15_000_000;
    private const double StartTemperature = 300;
    private const double EndTemperature = 4;
    private const int LargestRuin = 9;

    /// <summary>One time in this many, a berth is overlooked, so that other choices get a chance.</summary>
    private const int Blink = 12;

    private readonly CallOptions[] _calls;
    private readonly Schedule _schedule;
    private readonly SeededRandom _random = new(0x5_1AC4_A7E5);
    private readonly int[] _removed;
    private readonly Place[] _previous;
    private readonly double[] _rank;
    private readonly int[] _steps;
    private int _removedCount;

    public LargeNeighbourhoodSearch(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _schedule = new Schedule(calls, berthCount);
        _removed = new int[calls.Length];
        _previous = new Place[calls.Length];
        _rank = new double[calls.Length];
        _steps = new int[berthCount];
    }

    public Place[] Run()
    {
        if (_calls.Length == 0)
        {
            return [];
        }

        InsertInOrderOfRequest();
        var best = _schedule.Snapshot();
        var bestCost = _schedule.Cost;
        var start = _schedule.Work;

        while (bestCost > 0 && _schedule.Work - start < Budget)
        {
            var progress = (double)(_schedule.Work - start) / Budget;
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            var before = _schedule.Cost;
            Ruin();
            Recreate();

            if (_schedule.Cost > before - temperature * Math.Log(_random.Unit()))
            {
                Undo();
            }
            else if (_schedule.Cost < bestCost)
            {
                best = _schedule.Snapshot();
                bestCost = _schedule.Cost;
            }
        }

        return best;
    }

    private void InsertInOrderOfRequest()
    {
        foreach (var call in Enumerable.Range(0, _calls.Length).OrderBy(call => _calls[call].Requested))
        {
            Insert(call, blinks: false);
        }
    }

    /// <summary>Takes out calls close to a random one in time, or random ones. Calls left out always join in.</summary>
    private void Ruin()
    {
        var size = Math.Min(_calls.Length, 2 + _random.Below(LargestRuin));
        var centre = _schedule.ArrivalOf(_random.Below(_calls.Length));
        var scattered = _random.Below(4) == 0;
        for (var call = 0; call < _calls.Length; call++)
        {
            var distance = scattered ? 1 : Math.Abs((double)(_schedule.ArrivalOf(call) - centre));
            _rank[call] = distance * (0.5 + _random.Unit()) + (scattered ? _random.Unit() : 0);
        }

        _removedCount = 0;
        for (var taken = 0; taken < size; taken++)
        {
            var nearest = 0;
            for (var call = 1; call < _calls.Length; call++)
            {
                nearest = _rank[call] < _rank[nearest] ? call : nearest;
            }

            _rank[nearest] = double.PositiveInfinity;
            Take(nearest);
        }

        for (var call = 0; call < _calls.Length; call++)
        {
            if (!double.IsPositiveInfinity(_rank[call]) && !_schedule.PlaceOf(call).IsPlaced)
            {
                Take(call);
            }
        }
    }

    private void Take(int call)
    {
        _removed[_removedCount] = call;
        _previous[_removedCount] = _schedule.PlaceOf(call);
        _removedCount++;
        if (_schedule.PlaceOf(call).IsPlaced)
        {
            _schedule.Remove(call);
        }
    }

    private void Recreate()
    {
        _random.Shuffle(_removed, _removedCount, _previous);
        if (_random.Below(2) == 0)
        {
            SortByUrgency();
        }

        for (var index = 0; index < _removedCount; index++)
        {
            Insert(_removed[index], blinks: true);
        }
    }

    /// <summary>Stable insertion sort, high priority first with some noise; the list is short.</summary>
    private void SortByUrgency()
    {
        for (var index = 0; index < _removedCount; index++)
        {
            _rank[index] = _calls[_removed[index]].Priority + 1.5 * _random.Unit();
        }

        for (var index = 1; index < _removedCount; index++)
        {
            for (var other = index; other > 0 && _rank[other] > _rank[other - 1]; other--)
            {
                (_rank[other], _rank[other - 1]) = (_rank[other - 1], _rank[other]);
                (_removed[other], _removed[other - 1]) = (_removed[other - 1], _removed[other]);
                (_previous[other], _previous[other - 1]) = (_previous[other - 1], _previous[other]);
            }
        }
    }

    /// <summary>Berths are ordered shortest first, so a tie keeps the longer ones free.</summary>
    private void Insert(int call, bool blinks)
    {
        var berths = _calls[call].Berths;
        _schedule.FindEarliest(call, _steps);
        var place = Place.None;
        var earliest = ArrivalSteps.Count;
        for (var index = 0; index < berths.Length; index++)
        {
            if (_steps[index] < earliest && !(blinks && _random.Below(Blink) == 0))
            {
                earliest = _steps[index];
                place = new Place(berths[index], earliest);
            }
        }

        if (place.IsPlaced)
        {
            _schedule.Put(call, place);
        }
    }

    private void Undo()
    {
        for (var index = 0; index < _removedCount; index++)
        {
            if (_schedule.PlaceOf(_removed[index]).IsPlaced)
            {
                _schedule.Remove(_removed[index]);
            }
        }

        for (var index = 0; index < _removedCount; index++)
        {
            if (_previous[index].IsPlaced)
            {
                _schedule.Put(_removed[index], _previous[index]);
            }
        }
    }
}
