namespace SlackWater.Domain;

/// <summary>
/// Improves a day plan by taking some ships out and giving them the first free place again in another order.
/// A worse plan is accepted now and then, less often towards the end of a round (simulated annealing).
/// </summary>
/// <remarks>
/// Costs are counted in steps of waiting times priority. The numbers below were tuned on generated harbours
/// with 3 to 6 berths and 18 to 40 calls.
/// </remarks>
internal sealed class DayPlanSearch
{
    private const int Seed = 1;
    private const int Rounds = 12;
    private const double HighestTemperature = 600;
    private const double LowestTemperature = 15;
    private const int LargestRemoval = 14;
    private const double ForcedShare = 0.4;
    private const double AlignedShare = 0.7;
    private const double PassFirstPlace = 0.02;
    private const double PassBerth = 0.03;
    private const int WorkPerChange = 18;
    private const int LeftOutSteps = DayPlanCost.LeftOutMinutes / ArrivalSteps.Minutes;

    private readonly DayPlanCandidate[] _ships;
    private readonly DayPlanTimetable _timetable;
    private readonly Random _random = new(Seed);
    private readonly int[] _priority;
    private readonly int[] _requested;
    private readonly int[] _firstStep;

    // The ships that the current change touches, with the places they had before it.
    private readonly List<int> _moved = [];
    private readonly bool[] _isMoved;
    private readonly int[] _oldStep;
    private readonly int[] _oldBerth;

    private readonly int[] _order;
    private readonly double[] _rank;
    private readonly int[] _bestStep;
    private readonly int[] _bestBerth;
    private long _cost;
    private long _bestCost = long.MaxValue;

    // The cost if every ship that is taken out and not placed yet got its first possible place.
    private long _expectedCost;

    public DayPlanSearch(DayPlanCandidate[] ships, DayPlanTimetable timetable)
    {
        _ships = ships;
        _timetable = timetable;
        _priority = Array.ConvertAll(ships, ship => ship.Call.Priority);
        _firstStep = Array.ConvertAll(ships, ship => ship.FirstStep);
        var earliest = ships.Min(ship => ship.Call.Visit.RequestedArrival);
        _requested = Array.ConvertAll(
            ships,
            ship => (int)((ship.Call.Visit.RequestedArrival - earliest).Ticks / ArrivalSteps.Ticks));
        _isMoved = new bool[ships.Length];
        _oldStep = new int[ships.Length];
        _oldBerth = new int[ships.Length];
        _order = new int[ships.Length];
        _rank = new double[ships.Length];
        _bestStep = new int[ships.Length];
        _bestBerth = new int[ships.Length];
    }

    /// <summary>Searches until the timetable has done an amount of work or no better plan is possible.</summary>
    public IReadOnlyList<PlannedStay> Run(long budget)
    {
        PlaceInOrderOfRequest();
        var lowestCost = _firstStep.Select((step, ship) => (long)step * _priority[ship]).Sum();
        for (var round = 0; round < Rounds && _bestCost > lowestCost; round++)
        {
            var start = _timetable.Work;
            var end = budget * (round + 1) / Rounds;
            while (_timetable.Work < end && _bestCost > lowestCost)
            {
                var progress = (double)(_timetable.Work - start) / (end - start);
                Change(HighestTemperature * Math.Pow(LowestTemperature / HighestTemperature, progress));
            }
        }

        return
        [
            .. Enumerable.Range(0, _ships.Length)
                .Where(ship => _bestStep[ship] != DayPlanTimetable.LeftOut)
                .Select(ship => _ships[ship].StayAt(_bestStep[ship], _bestBerth[ship])),
        ];
    }

    private void PlaceInOrderOfRequest()
    {
        _expectedCost = _cost = _priority.Sum(priority => (long)priority * LeftOutSteps);
        foreach (var ship in Enumerable.Range(0, _ships.Length).OrderBy(ship => _ships[ship].Call.Visit.RequestedArrival))
        {
            TakeOut(ship);
            TryPlace(ship, long.MaxValue, isExact: true);
        }

        Accept();
    }

    private void Change(double temperature)
    {
        var limit = _cost - (long)(temperature * Math.Log(1 - _random.NextDouble()));
        _expectedCost = _cost;
        _timetable.AddWork(WorkPerChange);
        if (_random.NextDouble() >= ForcedShare || !TryForcePlace())
        {
            TakeOutNeighbours();
        }

        if (TryPlaceAgain(limit))
        {
            Accept();
        }
        else
        {
            Undo();
        }
    }

    private void Accept()
    {
        _cost = _expectedCost;
        if (_cost < _bestCost)
        {
            _bestCost = _cost;
            _timetable.Step.CopyTo(_bestStep, 0);
            _timetable.Berth.CopyTo(_bestBerth, 0);
        }

        ForgetMoves();
    }

    private void Undo()
    {
        foreach (var ship in _moved)
        {
            if (_timetable.Step[ship] != DayPlanTimetable.LeftOut)
            {
                _timetable.Remove(ship);
            }
        }

        foreach (var ship in _moved)
        {
            if (_oldStep[ship] != DayPlanTimetable.LeftOut)
            {
                _timetable.Place(ship, _oldStep[ship], _oldBerth[ship]);
            }
        }

        ForgetMoves();
    }

    private void ForgetMoves()
    {
        foreach (var ship in _moved)
        {
            _isMoved[ship] = false;
        }

        _moved.Clear();
    }

    private void TakeOut(int ship)
    {
        if (_isMoved[ship])
        {
            return;
        }

        var step = _timetable.Step[ship];
        _isMoved[ship] = true;
        _moved.Add(ship);
        _oldStep[ship] = step;
        _oldBerth[ship] = _timetable.Berth[ship];
        if (step == DayPlanTimetable.LeftOut)
        {
            _expectedCost -= (long)_priority[ship] * (LeftOutSteps - _firstStep[ship]);
        }
        else
        {
            _expectedCost -= (long)_priority[ship] * (step - _firstStep[ship]);
            _timetable.Remove(ship);
        }
    }

    /// <summary>Takes out ships that arrive around the same time, and some that have no place.</summary>
    private void TakeOutNeighbours()
    {
        const int Nearest = 5;
        const int MoreLeftOut = 5;
        var steps = _timetable.Step;
        var count = 1 + _random.Next(Math.Min(LargestRemoval, _ships.Length));
        var center = _random.Next(_ships.Length);
        var centerStep = steps[center];
        var time = _requested[center] + (centerStep == DayPlanTimetable.LeftOut ? _random.Next(ArrivalSteps.Count) : centerStep);
        for (var ship = 0; ship < _ships.Length; ship++)
        {
            var step = steps[ship];
            _order[ship] = ship;
            _rank[ship] = step == DayPlanTimetable.LeftOut
                ? 0
                : (Math.Abs(_requested[ship] + step - time) + Nearest) * _random.NextDouble();
        }

        Array.Sort(_rank, _order);
        for (var index = 0; index < Math.Min(_ships.Length, count + MoreLeftOut); index++)
        {
            if (index < count || steps[_order[index]] == DayPlanTimetable.LeftOut)
            {
                TakeOut(_order[index]);
            }
        }
    }

    /// <summary>
    /// Gives one ship a chosen place and takes out every ship in its way. This finds plans in which two ships
    /// block each other's first place, which no order of placing them can produce.
    /// </summary>
    private bool TryForcePlace()
    {
        var ship = _random.Next(_ships.Length);
        for (var attempt = 0; attempt < 5 && _timetable.Step[ship] == _firstStep[ship]; attempt++)
        {
            ship = _random.Next(_ships.Length);
        }

        var berth = _random.Next(_ships[ship].Berths.Length);
        var next = _ships[ship].NextStep[berth];
        var target = next[_random.NextDouble() < AlignedShare ? AlignedStep(ship) : EarlierStep(ship, next[0])];
        if (target == _ships[ship].Steps || target == _timetable.Step[ship])
        {
            return false;
        }

        TakeOut(ship);
        for (var other = 0; other < _ships.Length; other++)
        {
            if (_timetable.Step[other] == DayPlanTimetable.LeftOut || _timetable.IsInTheWay(other, ship, target, berth))
            {
                TakeOut(other);
            }
        }

        _timetable.Place(ship, target, berth);
        _expectedCost += (long)_priority[ship] * (target - _firstStep[ship]);
        return true;
    }

    /// <summary>A step before the present one, more often far before it than just before it.</summary>
    private int EarlierStep(int ship, int first)
    {
        var steps = _ships[ship].Steps;
        var now = _timetable.Step[ship] == DayPlanTimetable.LeftOut ? steps : _timetable.Step[ship];
        return first < now ? first + (int)((now - first) * _random.NextDouble() * _random.NextDouble()) : steps;
    }

    /// <summary>A step at which a transit of the ship starts or ends together with one of another ship.</summary>
    private int AlignedStep(int ship)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var other = _random.Next(_ships.Length);
            if (other == ship || _timetable.Step[other] == DayPlanTimetable.LeftOut)
            {
                continue;
            }

            var step = _timetable.StepBeside(ship, _firstStep[ship], _random.Next(4), other, _random.Next(4));
            if (step >= 0 && step < _ships[ship].Steps)
            {
                return step;
            }
        }

        return _ships[ship].Steps;
    }

    /// <summary>Places the ships that were taken out, or stops as soon as the plan cannot stay within the limit.</summary>
    private bool TryPlaceAgain(long limit)
    {
        var sorting = _random.Next(4);
        for (var index = 0; index < _moved.Count; index++)
        {
            _order[index] = _moved[index];
            _rank[index] = Rank(_moved[index], sorting);
        }

        Array.Sort(_rank, _order, 0, _moved.Count);
        for (var index = 0; index < _moved.Count; index++)
        {
            var ship = _order[index];
            if (_timetable.Step[ship] == DayPlanTimetable.LeftOut && !TryPlace(ship, limit, isExact: false))
            {
                return false;
            }
        }

        return _expectedCost <= limit;
    }

    private double Rank(int ship, int sorting)
    {
        var chance = _random.NextDouble();
        return sorting switch
        {
            0 => chance,
            1 => _requested[ship] + (40 * chance),
            2 => (-1.5 * chance) - _priority[ship],
            _ => _requested[ship] + _firstStep[ship] - (20 * chance * _priority[ship]),
        };
    }

    /// <summary>Gives a ship its first free place or leaves it out, unless that costs more than the limit allows.</summary>
    private bool TryPlace(int ship, long limit, bool isExact)
    {
        var candidate = _ships[ship];
        var latest = _firstStep[ship] + ((limit - _expectedCost) / _priority[ship]);
        var best = (int)Math.Min(candidate.Steps, latest + 1);
        var bestBerth = -1;
        var count = candidate.Berths.Length;
        var shift = isExact ? 0 : _random.Next(count);
        for (var index = 0; index < count; index++)
        {
            var berth = (index + shift) % count;
            if (!isExact && _random.NextDouble() < PassBerth)
            {
                continue;
            }

            var step = _timetable.FirstFit(ship, berth, 0, best);
            if (step is { } first && !isExact && _random.NextDouble() < PassFirstPlace)
            {
                step = _timetable.FirstFit(ship, berth, first + 1, best);
            }

            if (step is { } fit)
            {
                best = fit;
                bestBerth = berth;
            }
        }

        if (bestBerth >= 0)
        {
            _timetable.Place(ship, best, bestBerth);
        }

        var steps = bestBerth >= 0 ? best : LeftOutSteps;
        _expectedCost += (long)_priority[ship] * (steps - _firstStep[ship]);
        return steps <= latest;
    }
}
