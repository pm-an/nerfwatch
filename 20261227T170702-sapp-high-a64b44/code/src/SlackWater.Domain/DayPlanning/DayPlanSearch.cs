namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Looks for a cheap plan by simulated annealing: take some calls out of the plan, put them back in another order,
/// and keep the result when it is cheaper or, early in the search, not much dearer.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int Seed = 1;
    private const int MostCallsPerRound = 16;
    private const double FirstTemperature = 2500;
    private const double LastTemperature = 250;

    // The shares were found by experiment: free time leads to early arrivals, dear time to plans that spare scarce water.
    private static readonly double[] PriceShares = [0, 0.3, 0.6, 1];

    private readonly PlannableCall[] _calls;
    private readonly Random _random = new(Seed);
    private readonly DayPlanDraft _current;
    private readonly DayPlanDraft _trial;
    private readonly DayPlanDraft _best;
    private readonly ArrivalWindow[][][] _windowsByShare;
    private readonly double[] _sortKeys;
    private readonly int[] _order;
    private readonly SearchBudget _budget;
    private readonly long _lowestThinkableCost;

    public DayPlanSearch(DayPlanProblem problem)
    {
        _calls = problem.Calls;
        _sortKeys = new double[_calls.Length];
        _order = new int[_calls.Length];
        _budget = new SearchBudget(_calls.Length, problem.Lanes.Count);
        _lowestThinkableCost = _calls.Sum(call => call.CostAt(call.FirstOpenStep));

        ModeInChannel[][] channels = [.. _calls.Select(call => call.Modes.Select(mode => new ModeInChannel(mode, problem.Lanes)).ToArray())];
        _current = PlanInOrderOfRequest(problem, channels);
        _trial = CopyOfCurrent(problem);
        _best = CopyOfCurrent(problem);

        var prices = new ScarcityPrices(problem, _current.Cost);
        _windowsByShare = [.. PriceShares.Select(share => WindowsAt(share, prices, channels))];
    }

    public DayPlanDraft Run()
    {
        var used = 0.0;
        for (var round = 1; used < 1 && _best.Cost > _lowestThinkableCost; round++)
        {
            Replan(TakeOutNeighbours());
            var temperature = FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, used);
            var accepted = _trial.Cost <= _current.Cost - (temperature * Math.Log(1 - _random.NextDouble()));
            if (accepted)
            {
                _current.CopyFrom(_trial);
            }
            else
            {
                _trial.CopyFrom(_current);
            }

            if (_current.Cost < _best.Cost)
            {
                _best.CopyFrom(_current);
            }

            used = _budget.UsedBy(round, _trial.WindowsTried);
        }

        return _best;
    }

    private DayPlanDraft PlanInOrderOfRequest(DayPlanProblem problem, ModeInChannel[][] channels)
    {
        var draft = new DayPlanDraft(problem);
        foreach (var call in Enumerable.Range(0, _calls.Length).OrderBy(call => _calls[call].Visit.RequestedArrival))
        {
            draft.TryPlan(call, ArrivalWindow.CheapestFirst(_calls[call], channels[call], (_, _, _) => 0), _random, skipChance: 0);
        }

        return draft;
    }

    private DayPlanDraft CopyOfCurrent(DayPlanProblem problem)
    {
        var copy = new DayPlanDraft(problem);
        copy.CopyFrom(_current);
        return copy;
    }

    private ArrivalWindow[][] WindowsAt(double share, ScarcityPrices prices, ModeInChannel[][] channels) =>
    [
        .. _calls.Select((call, index) => ArrivalWindow.CheapestFirst(
            call, channels[index], (mode, berth, step) => share * prices.PriceOf(index, mode, berth, step))),
    ];

    /// <summary>Takes calls out that use the channel around the same moment, and some of the calls that have no place.</summary>
    private ReadOnlySpan<int> TakeOutNeighbours()
    {
        const double leastSpread = 0.3;
        var typicalDistance = TimeSpan.FromHours(7).Ticks;
        var moment = PickMoment();
        for (var call = 0; call < _calls.Length; call++)
        {
            _order[call] = call;
            _sortKeys[call] = _trial.IsPlanned(call)
                ? _trial.DistanceTo(moment, call) * (leastSpread + _random.NextDouble())
                : typicalDistance * _random.NextDouble();
        }

        Array.Sort(_sortKeys, _order);
        var taken = _order.AsSpan(0, _random.Next(1, Math.Min(_calls.Length, MostCallsPerRound) + 1));
        _trial.Remove(taken);
        return taken;
    }

    private long PickMoment()
    {
        var call = _random.Next(_calls.Length);
        if (!_trial.IsPlanned(call))
        {
            return _calls[call].Visit.RequestedArrival.UtcTicks;
        }

        return _random.Next(2) == 0 ? _trial.ArrivalOf(call) : _trial.DepartureOf(call);
    }

    /// <summary>Puts calls back, half of the time in a random order and else roughly by priority.</summary>
    private void Replan(ReadOnlySpan<int> calls)
    {
        const double skipChance = 0.3;
        const double leastPriorityWeight = 0.5;
        var byPriority = _random.Next(2) == 0;
        for (var i = 0; i < calls.Length; i++)
        {
            _sortKeys[i] = byPriority ? -_calls[calls[i]].Priority * (leastPriorityWeight + _random.NextDouble()) : _random.NextDouble();
        }

        Array.Sort(_sortKeys, _order, 0, calls.Length);
        var windows = _windowsByShare[_random.Next(_windowsByShare.Length)];
        foreach (var call in calls)
        {
            _trial.TryPlan(call, windows[call], _random, skipChance);
        }
    }
}
