namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing. Every round takes a few calls that lie close together in time out of the schedule and puts
/// them back in another order. A worse schedule is kept with a chance that shrinks as the work limit comes closer.
/// </summary>
internal sealed class DaySearch
{
    private const int Seed = 1;
    private const int WorkPerRound = 20;
    private const int MostTakenOut = 9;
    private const int SeedAttempts = 3;
    private const double StartTemperature = 3_000;
    private const double EndTemperature = 60;
    private const double SkipChance = 0.05;
    private const double RetryLeftOutChance = 0.2;
    private const double RequestOrderNoise = 100;

    private readonly CallOptions[] _calls;
    private readonly long _workLimit;
    private readonly DaySchedule _schedule;
    private readonly Random _random = new(Seed);
    private readonly int[] _order;
    private readonly double[] _keys;
    private readonly Placement[] _before;

    public DaySearch(CallOptions[] calls, int berthCount, long workLimit)
    {
        _calls = calls;
        _workLimit = workLimit;
        _schedule = new DaySchedule(calls, berthCount);
        _order = new int[calls.Length];
        _keys = new double[calls.Length];
        _before = new Placement[calls.Length];
    }

    public Placement[] Run()
    {
        PlaceInRequestOrder();
        var cost = Enumerable.Range(0, _calls.Length).Sum(_schedule.Cost);
        var leastCost = Enumerable.Range(0, _calls.Length).Sum(LeastCost);
        var best = _schedule.Copy();
        var bestCost = cost;
        var work = 0L;
        for (var round = 1L; bestCost > leastCost && work < _workLimit; round++)
        {
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, (double)work / _workLimit);
            cost += PlayRound(-temperature * Math.Log(1 - _random.NextDouble()));
            if (cost < bestCost)
            {
                bestCost = cost;
                best = _schedule.Copy();
            }

            work = _schedule.Probes + (round * (WorkPerRound + _calls.Length));
        }

        return best;
    }

    private void PlaceInRequestOrder()
    {
        foreach (var call in Enumerable.Range(0, _calls.Length).OrderBy(call => _calls[call].Arrival))
        {
            _schedule.PlaceFirstFree(call, CallOptions.StepCount, _random, 0);
        }
    }

    /// <summary>Returns the change in cost, which is at most the allowed increase.</summary>
    private long PlayRound(double allowedIncrease)
    {
        var count = Math.Min(_random.Next(1, MostTakenOut + 1), _calls.Length);
        ChooseNeighbours();
        var costBefore = 0L;
        for (var i = 0; i < count; i++)
        {
            var call = _order[i];
            _before[i] = _schedule[call];
            costBefore += _schedule.Cost(call);
        }

        TakeOut(count);
        var chosen = _order.AsSpan(0, count).ToArray();
        ShuffleOrder(count);
        if (TryPutBack(count, costBefore + allowedIncrease, out var costAfter))
        {
            return costAfter - costBefore;
        }

        TakeOut(count);
        for (var i = 0; i < count; i++)
        {
            _schedule.Place(chosen[i], _before[i]);
        }

        return 0;
    }

    private void TakeOut(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _schedule.Remove(_order[i]);
        }
    }

    /// <summary>Orders the calls by how close they are to an earlier slot of one delayed call, which comes first.</summary>
    private void ChooseNeighbours()
    {
        var target = _random.Next(_calls.Length);
        for (var attempt = 1; attempt < SeedAttempts && _schedule[target].Step == 0; attempt++)
        {
            target = _random.Next(_calls.Length);
        }

        var options = _calls[target];
        var offset = _random.Next(Math.Min(_schedule[target].Step + 1, CallOptions.StepCount)) * CallOptions.StepMinutes;
        var arrival = options.Arrival + offset;
        var departure = options.Departure + offset;
        for (var call = 0; call < _calls.Length; call++)
        {
            _order[call] = call;
            _keys[call] = _schedule[call].IsPlanned
                ? Distance(call, arrival, departure) * _random.NextDouble()
                : _random.NextDouble() < RetryLeftOutChance ? 0 : double.MaxValue;
        }

        _keys[target] = -1;
        Array.Sort(_keys, _order);
    }

    private int Distance(int call, int arrival, int departure)
    {
        var options = _calls[call];
        var offset = _schedule[call].Step * CallOptions.StepMinutes;
        var otherArrival = options.Arrival + offset;
        var otherDeparture = options.Departure + offset;
        return Math.Min(
            Math.Min(Math.Abs(otherArrival - arrival), Math.Abs(otherArrival - departure)),
            Math.Min(Math.Abs(otherDeparture - arrival), Math.Abs(otherDeparture - departure)));
    }

    /// <summary>Puts the calls that were taken out in random order, by priority, by request, or the target first.</summary>
    private void ShuffleOrder(int count)
    {
        var rule = _random.Next(4);
        for (var i = 0; i < count; i++)
        {
            var options = _calls[_order[i]];
            var chance = _random.NextDouble();
            _keys[i] = rule switch
            {
                0 => -options.Priority * (0.5 + chance),
                1 => options.Arrival + (chance * RequestOrderNoise),
                2 when i == 0 => -1,
                _ => chance,
            };
        }

        Array.Sort(_keys, _order, 0, count);
    }

    private bool TryPutBack(int count, double costLimit, out long cost)
    {
        cost = 0;
        var leastCostOfRest = 0L;
        for (var i = 0; i < count; i++)
        {
            leastCostOfRest += LeastCost(_order[i]);
        }

        for (var i = 0; i < count; i++)
        {
            var call = _order[i];
            leastCostOfRest -= LeastCost(call);
            _schedule.PlaceFirstFree(call, StepLimit(call, costLimit - cost - leastCostOfRest), _random, SkipChance);
            cost += _schedule.Cost(call);
            if (cost + leastCostOfRest > costLimit)
            {
                return false;
            }
        }

        return true;
    }

    private long LeastCost(int call) => _calls[call].Cost(_calls[call].Next[0]);

    /// <summary>The first step that costs more than the limit.</summary>
    private int StepLimit(int call, double costLimit) =>
        (int)Math.Clamp((costLimit / _calls[call].Cost(1)) + 1, 0, CallOptions.StepCount);
}
