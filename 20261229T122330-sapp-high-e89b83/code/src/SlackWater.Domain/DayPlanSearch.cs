namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over whole plans. Every round takes a few calls out of the plan and puts them back one by one,
/// each at its first free step. The order decides who waits, so the order is what the search varies.
/// </summary>
internal sealed class DayPlanSearch
{
    /// <summary>About four seconds of an unoptimised build. Work is counted instead of time, so a plan can be repeated.</summary>
    private const long MostWork = 50_000_000;
    private const long WorkPerRound = 60;
    private const int WorkForSmallHarbours = 500;

    private const double FirstTemperature = 3000;
    private const double LastTemperature = 50;
    private const int MostRemoved = 8;
    private const double PushInShare = 0.2;
    private const double RetryShare = 0.5;
    private const int PushInAttempts = 30;
    private const int RequestSpreadSteps = 120;
    private const int TransitSteps = 12;

    private readonly DayPlanProblem _problem;
    private readonly Random _random = new(1);
    private readonly long[] _requestedStep;
    private readonly long[] _staySteps;
    private readonly long[] _bestSaving;
    private readonly double[] _keys;
    private readonly List<int> _removed = [];
    private readonly Comparison<int> _byKey;

    public DayPlanSearch(DayPlanProblem problem)
    {
        _problem = problem;
        _requestedStep = [.. problem.Calls.Select(call => call.Visit.RequestedArrival.UtcTicks / ArrivalSteps.TicksPerStep)];
        _staySteps = [.. problem.Calls.Select(call => call.Visit.Stay.Ticks / ArrivalSteps.TicksPerStep)];
        _bestSaving = [.. problem.Calls.Select((_, call) => problem.FirstOpenStep(call) is { } step ? problem.SavingAt(call, step) : 0)];
        _keys = new double[problem.Calls.Count];
        _byKey = (one, other) => _keys[one].CompareTo(_keys[other]);
    }

    public DayPlanDraft Run()
    {
        var current = PlaceInOrderOfRequest();
        var trial = new DayPlanDraft(_problem);
        var best = new DayPlanDraft(_problem);
        var lowestCost = trial.Cost - _bestSaving.Sum();
        best.CopyFrom(current);
        var size = (long)_problem.Calls.Count;
        var budget = Math.Min(MostWork, size * size * size * size * WorkForSmallHarbours);
        for (long rounds = 0, work = 0; work < budget && best.Cost > lowestCost; rounds++)
        {
            var temperature = FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, (double)work / budget);
            var limit = current.Cost - (temperature * Math.Log(1 - _random.NextDouble()));
            trial.CopyFrom(current);
            RemoveSome(trial);
            PutBack(trial, limit);
            if (trial.Cost < limit)
            {
                (current, trial) = (trial, current);
            }

            if (current.Cost < best.Cost)
            {
                best.CopyFrom(current);
            }

            work = current.Work + trial.Work + (rounds * (WorkPerRound + size));
        }

        return best;
    }

    private DayPlanDraft PlaceInOrderOfRequest()
    {
        var draft = new DayPlanDraft(_problem);
        foreach (var call in Enumerable.Range(0, _problem.Calls.Count).OrderBy(call => _requestedStep[call]))
        {
            draft.PlaceAtFirstFreeStep(call);
        }

        return draft;
    }

    private void RemoveSome(DayPlanDraft plan)
    {
        _removed.Clear();
        for (var call = 0; call < _keys.Length; call++)
        {
            if (!plan.IsPlaced(call) && _random.NextDouble() < RetryShare)
            {
                _removed.Add(call);
            }
        }

        var chosen = _random.Next(_keys.Length);
        if (_random.NextDouble() < PushInShare)
        {
            PushInEarlier(plan, chosen);
        }
        else
        {
            RemoveNeighbours(plan, chosen);
        }
    }

    /// <summary>Forces a call into an earlier place, preferably where its tide window starts.</summary>
    private void PushInEarlier(DayPlanDraft plan, int call)
    {
        var limit = plan.IsPlaced(call) ? plan.StepOf(call) : ArrivalSteps.Count;
        for (var attempt = 0; attempt < PushInAttempts && limit > 0; attempt++)
        {
            var berth = _random.Next(_problem.Berths.Count);
            var step = _random.Next(limit);
            var open = _problem.OpenSteps[call][berth];
            if (!open.Contains(step))
            {
                continue;
            }

            while (step > 0 && open.Contains(step - 1) && _random.Next(4) > 0)
            {
                step--;
            }

            if (!_removed.Remove(call) && plan.IsPlaced(call))
            {
                plan.Remove(call);
            }

            plan.PushIn(call, berth, step, _removed);
            return;
        }
    }

    /// <summary>Takes out a call and the calls that arrive or leave around the same time.</summary>
    private void RemoveNeighbours(DayPlanDraft plan, int call)
    {
        var byTransits = _random.Next(4) > 0;
        for (var other = 0; other < _keys.Length; other++)
        {
            var distance = byTransits ? TransitDistance(plan, call, other) : 1;
            _keys[other] = plan.IsPlaced(other) ? distance * (0.5 + _random.NextDouble()) : double.MaxValue;
        }

        for (var count = 1 + _random.Next(MostRemoved); count > 0; count--)
        {
            var nearest = Array.IndexOf(_keys, _keys.Min());
            if (_keys[nearest] == double.MaxValue)
            {
                return;
            }

            _keys[nearest] = double.MaxValue;
            plan.Remove(nearest);
            _removed.Add(nearest);
        }
    }

    /// <summary>The steps between the two transits of two calls that lie closest together.</summary>
    private long TransitDistance(DayPlanDraft plan, int one, int other)
    {
        var (oneArrival, otherArrival) = (_requestedStep[one] + plan.StepOf(one), _requestedStep[other] + plan.StepOf(other));
        var (oneDeparture, otherDeparture) = (oneArrival + _staySteps[one], otherArrival + _staySteps[other]);
        return Math.Min(
            Math.Min(Math.Abs(oneArrival - otherArrival), Math.Abs(oneDeparture - otherDeparture)),
            Math.Min(Math.Abs(oneArrival - otherDeparture), Math.Abs(oneDeparture - otherArrival)));
    }

    /// <summary>Puts the removed calls back, unless even the best places for the rest cannot bring the cost below the limit.</summary>
    private void PutBack(DayPlanDraft plan, double limit)
    {
        SortRemoved();
        var possibleSaving = _removed.Sum(call => _bestSaving[call]);
        foreach (var call in _removed)
        {
            if (plan.Cost - possibleSaving >= limit)
            {
                return;
            }

            possibleSaving -= _bestSaving[call];
            plan.PlaceAtFirstFreeStep(call);
        }
    }

    /// <summary>Mostly the calls that cost most per hour at the berth go first, sometimes the earliest, sometimes any.</summary>
    private void SortRemoved()
    {
        var order = _random.Next(10);
        foreach (var call in _removed)
        {
            var chance = _random.NextDouble();
            _keys[call] = order switch
            {
                < 2 => chance,
                < 4 => _requestedStep[call] + (chance * RequestSpreadSteps),
                _ => -_problem.Calls[call].Priority * (0.5 + chance) / (_staySteps[call] + TransitSteps),
            };
        }

        _removed.Sort(_byKey);
    }
}
