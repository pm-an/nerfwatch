namespace SlackWater.Domain;

/// <summary>
/// Improves a day plan by simulated annealing: take some calls that compete for the same water out of the plan,
/// put them back in another order, and keep the result when it is cheaper or not much dearer.
/// The seed and the amount of work are fixed, so the same input always gives the same plan.
/// </summary>
internal sealed class PlanSearch(CallOptions[] calls, Func<Schedule> emptySchedule, int berthCount)
{
    private const int Seed = 1;

    // Half of the rounds start afresh because a single one easily settles on a poor choice of calls to leave out.
    private const int FreshRounds = 4;
    private const int RefiningRounds = 4;
    private const int MostWorkPerRound = 4_000_000;
    private const int WorkPerRoundAndCall = 220_000;
    private const int WorkPerInsertion = 10;

    // Temperatures are in cost units: a plan that is this much dearer is kept about once in three times.
    private const double FreshTemperature = 3000;
    private const double RefiningTemperature = 1000;
    private const double FinalTemperature = 100;

    private const int MostCallsMoved = 14;
    private const double PassOverChance = 0.1;
    private const double JoinChance = 0.8;
    private const int LongestPassOver = 24;
    private const double AnyBerthFirstChance = 0.25;
    private const double OneBerthOnlyChance = 0.05;

    private readonly Random _random = new(Seed);
    private readonly int[] _moved = new int[calls.Length];
    private readonly double[] _keys = new double[calls.Length];
    private readonly double _workPerRound = Math.Min(MostWorkPerRound, (double)WorkPerRoundAndCall * calls.Length);
    private long _work;

    public Schedule Run()
    {
        var lowestCost = calls.Sum(call => call.CostAt(call.NextOpenStep(0)));
        var best = emptySchedule();
        for (var round = 0; round < FreshRounds + RefiningRounds && best.Cost > lowestCost; round++)
        {
            var isFresh = round < FreshRounds;
            var found = Anneal(isFresh ? FirstPlan() : best, isFresh ? FreshTemperature : RefiningTemperature);
            if (found.Cost < best.Cost)
            {
                best = found;
            }
        }

        return best;
    }

    /// <summary>The cheapest plan met on a walk that starts out bold and ends careful.</summary>
    private Schedule Anneal(Schedule start, double hottest)
    {
        var (current, candidate, best) = (emptySchedule(), emptySchedule(), emptySchedule());
        current.CopyFrom(start);
        best.CopyFrom(start);
        _work = 0;
        while (_work < _workPerRound)
        {
            candidate.CopyFrom(current);
            Rebuild(candidate);
            var temperature = hottest * Math.Pow(FinalTemperature / hottest, _work / _workPerRound);
            if (candidate.Cost < current.Cost - (temperature * Math.Log(1 - _random.NextDouble())))
            {
                (current, candidate) = (candidate, current);
                if (current.Cost < best.Cost)
                {
                    best.CopyFrom(current);
                }
            }
        }

        return best;
    }

    private Schedule FirstPlan()
    {
        var plan = emptySchedule();
        foreach (var call in Enumerable.Range(0, calls.Length).OrderBy(call => calls[call].Requested))
        {
            Insert(plan, call);
        }

        return plan;
    }

    private void Rebuild(Schedule plan)
    {
        var count = Math.Min(1 + _random.Next(MostCallsMoved), calls.Length);
        ChooseCompetitors(plan);
        for (var index = 0; index < count; index++)
        {
            plan.Remove(_moved[index]);
        }

        ChooseOrder(count);
        for (var index = 0; index < count; index++)
        {
            Insert(plan, _moved[index]);
        }
    }

    /// <summary>Puts the calls first that come or go around one random moment.</summary>
    private void ChooseCompetitors(Schedule plan)
    {
        var centre = _random.Next(calls.Length);
        var requested = calls[centre].Requested;
        var moment = requested + (long)(_random.NextDouble() * (ArrivalOf(plan, centre) - requested));
        for (var call = 0; call < calls.Length; call++)
        {
            var arrival = ArrivalOf(plan, call);
            var distance = Math.Min(Math.Abs(arrival - moment), Math.Abs(arrival + calls[call].Stay - moment));
            _moved[call] = call;
            _keys[call] = call == centre ? -1 : distance * (0.5 + _random.NextDouble());
        }

        Array.Sort(_keys, _moved);
        _work += calls.Length;
    }

    private void ChooseOrder(int count)
    {
        var rule = _random.Next(4);
        for (var index = 0; index < count; index++)
        {
            var options = calls[_moved[index]];
            var chance = _random.NextDouble();
            _keys[index] = rule switch
            {
                0 => chance,
                1 => chance - options.Call.Priority,
                2 => options.Requested,
                _ => options.Stay * (0.7 + chance) / options.Call.Priority,
            };
        }

        Array.Sort(_keys, _moved, 0, count);
    }

    /// <summary>Takes the earliest free place, except that a small chance to pass over one leaves room for the calls that follow.</summary>
    private void Insert(Schedule plan, int call)
    {
        var oneBerthOnly = _random.NextDouble() < OneBerthOnlyChance;
        var firstBerth = oneBerthOnly || _random.NextDouble() < AnyBerthFirstChance ? _random.Next(berthCount) : 0;
        var berths = new BerthTurns(firstBerth, oneBerthOnly ? 1 : berthCount);
        var place = plan.EarliestPlace(call, 0, berths);
        while (place is { } passed && _random.NextDouble() < PassOverChance)
        {
            var next = _random.NextDouble() < JoinChance
                ? plan.NextJoinedStep(call, passed.Step)
                : passed.Step + 1 + _random.Next(LongestPassOver);
            place = plan.EarliestPlace(call, next, berths);
        }

        _work += WorkPerInsertion;
        if (place is { } chosen)
        {
            plan.Add(call, chosen);
        }
    }

    private long ArrivalOf(Schedule plan, int call) =>
        plan.PlaceOf(call) is { } place ? calls[call].ArrivalAt(place.Step) : calls[call].Requested;
}
