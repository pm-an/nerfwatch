namespace SlackWater.Domain;

/// <summary>
/// Looks for a cheap day plan by simulated annealing: time after time it takes some calls out of the plan,
/// puts them back in another order and keeps the result when it is cheaper, or now and then when it is not.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int Seed = 1;
    private const int MostTakenOut = 10;
    private const double AnywhereChance = 0.3;

    // Temperatures are costs: a plan that costs this much more is still accepted about one time in three.
    private const double FirstTemperature = 3000;
    private const double LastTemperature = 100;

    private readonly DayPlanModel _model;
    private readonly Random _random = new(Seed);
    private readonly DaySchedule _schedule;
    private readonly int[] _priorities;
    private readonly double[] _requests;
    private readonly double[] _stays;
    private readonly int[] _lowestCosts;
    private readonly int[] _calls;
    private readonly double[] _keys;

    public DayPlanSearch(DayPlanModel model)
    {
        _model = model;
        _schedule = new DaySchedule(model, _random);
        var origin = model.Calls.Min(call => call.Visit.RequestedArrival);
        _priorities = [.. model.Calls.Select(call => call.Priority)];
        _requests = [.. model.Calls.Select(call => (call.Visit.RequestedArrival - origin) / ArrivalGrid.Step)];
        _stays = [.. model.Calls.Select(call => call.Visit.Stay / ArrivalGrid.Step)];
        _lowestCosts = [.. model.Calls.Select((_, call) => LowestCostOf(call))];
        _calls = new int[model.Calls.Count];
        _keys = new double[model.Calls.Count];
    }

    public Placement[] Run(long effort)
    {
        var cost = PlaceInOrderOfRequest();
        var current = _schedule.Placements.ToArray();
        var (best, bestCost) = (current.ToArray(), cost);
        var lowestCost = _lowestCosts.Sum(lowest => (long)lowest);
        while (bestCost > lowestCost && _schedule.Effort < effort)
        {
            var progress = (double)_schedule.Effort / effort;
            var temperature = FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, progress);
            var limit = cost - (temperature * Math.Log(1 - _random.NextDouble()));
            var chosen = ChooseCalls();
            _schedule.TakeOut(chosen);
            PutInRandomOrder(chosen);
            if (PlaceWithin(limit, chosen) is not { } newCost)
            {
                _schedule.Restore(current);
                continue;
            }

            cost = newCost;
            _schedule.Placements.CopyTo(current);
            if (cost < bestCost)
            {
                bestCost = cost;
                current.CopyTo(best, 0);
            }
        }

        return best;
    }

    private long PlaceInOrderOfRequest()
    {
        foreach (var call in Enumerable.Range(0, _calls.Length).OrderBy(call => _requests[call]))
        {
            _schedule.TryPlace(call, withSkipping: false);
        }

        return Enumerable.Range(0, _calls.Length).Sum(call => (long)CostOf(call));
    }

    /// <summary>Every call that is left out, and some that have a place: mostly calls close in time, sometimes any.</summary>
    private Span<int> ChooseCalls()
    {
        var middle = ArrivalOf(_random.Next(_calls.Length));
        var anywhere = _random.NextDouble() < AnywhereChance;
        var count = 1 + _random.Next(MostTakenOut);
        for (var call = 0; call < _calls.Length; call++)
        {
            _calls[call] = call;
            if (_schedule.Placements[call].Variant is null)
            {
                _keys[call] = -1;
                count++;
            }
            else
            {
                var distance = anywhere ? 1 : Math.Abs(ArrivalOf(call) - middle);
                _keys[call] = distance * (0.3 + _random.NextDouble());
            }
        }

        Array.Sort(_keys, _calls);
        return _calls.AsSpan(0, Math.Min(count, _calls.Length));
    }

    /// <summary>Picks one of several ways to decide who goes first, each with some chance in it.</summary>
    private void PutInRandomOrder(Span<int> calls)
    {
        var order = _random.Next(8);
        for (var index = 0; index < calls.Length; index++)
        {
            var call = calls[index];
            var chance = _random.NextDouble();
            _keys[index] = order switch
            {
                < 3 => chance,
                < 5 => chance - _priorities[call],
                5 => _requests[call],
                6 => _stays[call] / _priorities[call] * (0.7 + (0.6 * chance)),
                _ => _requests[call] - (60 * _priorities[call]) + (120 * chance),
            };
        }

        _keys.AsSpan(0, calls.Length).Sort(calls);
    }

    /// <summary>Puts the calls back one by one. Gives up with null as soon as the plan must cost the limit or more.</summary>
    private long? PlaceWithin(double limit, ReadOnlySpan<int> calls)
    {
        var cost = 0L;
        for (var call = 0; call < _calls.Length; call++)
        {
            cost += CostOf(call);
        }

        foreach (var call in calls)
        {
            cost += _lowestCosts[call] - CostOf(call);
        }

        foreach (var call in calls)
        {
            if (cost >= limit)
            {
                return null;
            }

            _schedule.TryPlace(call, withSkipping: true);
            cost += CostOf(call) - _lowestCosts[call];
        }

        return cost < limit ? cost : null;
    }

    private double ArrivalOf(int call) => _requests[call] + _schedule.Placements[call].Step;

    private int CostOf(int call) => CostOf(call, _schedule.Placements[call]);

    private int CostOf(int call, Placement placement) => placement.Variant is null
        ? DayPlanCost.LeftOut(_priorities[call])
        : DayPlanCost.Planned(_priorities[call], placement.Step * ArrivalGrid.Step);

    private int LowestCostOf(int call) => _model.FreeArrivals[call].Min(free => free.First()) is { } step
        ? DayPlanCost.Planned(_priorities[call], step * ArrivalGrid.Step)
        : DayPlanCost.LeftOut(_priorities[call]);
}
