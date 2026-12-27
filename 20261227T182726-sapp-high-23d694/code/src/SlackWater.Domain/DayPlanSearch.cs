namespace SlackWater.Domain;

/// <summary>
/// Looks for a cheap day plan by simulated annealing: it takes a few calls out of the plan and puts them back in another
/// order, again and again. A worse plan is sometimes kept, ever less so towards the end, so that the search does not get
/// stuck. A search that is done early starts anew, as luck plays a part. The random numbers have a fixed seed and the
/// effort is counted in work, so the same input gives the same plan.
/// </summary>
internal sealed class DayPlanSearch
{
    // Measured in an unoptimised build, the most work takes about half of the 10 seconds a plan may take.
    private const long MostWork = 55_000_000;
    private const long WorkPerPair = 50_000;
    private const int WorkPerRound = 20;
    private const int MostRuns = 4;

    private const int Seed = 1;
    private const double FirstTolerance = 1500;
    private const double LastTolerance = 300;
    private const double ShareOfForcedRounds = 0.8;
    private const double ShareOfForcedFirstSteps = 0.33;
    private const int MostCallsTakenOut = 8;

    private readonly DayPlanProblem _problem;
    private readonly WorkMeter _meter;
    private readonly Random _random = new(Seed);
    private readonly int _runs;
    private readonly long _workPerRun;
    private readonly int _lowestCost;
    private readonly int[] _queue;
    private readonly double[] _keys;
    private DayPlanDraft _draft;
    private long _workBeforeRun;

    public DayPlanSearch(DayPlanProblem problem, WorkMeter meter)
    {
        _problem = problem;
        _meter = meter;
        var wantedWork = Math.Max(1, WorkPerPair * problem.CallCount * problem.CallCount);
        _runs = (int)Math.Clamp(Math.Round((double)MostWork / wantedWork), 1, MostRuns);
        _workPerRun = Math.Min(wantedWork, MostWork / _runs);
        _lowestCost = Enumerable.Range(0, problem.CallCount).Sum(problem.LowestCost);
        _draft = new DayPlanDraft(problem, meter);
        _queue = new int[problem.CallCount];
        _keys = new double[problem.CallCount];
    }

    public IReadOnlyList<PlannedStay> Run()
    {
        var best = RunOnce();
        for (var run = 1; run < _runs && best.Cost > _lowestCost; run++)
        {
            _workBeforeRun = _meter.Done;
            _draft = new DayPlanDraft(_problem, _meter);
            var other = RunOnce();
            if (other.Cost < best.Cost)
            {
                best = other;
            }
        }

        return best.ToStays();
    }

    private DayPlanDraft RunOnce()
    {
        PlaceLeftOutCalls(double.PositiveInfinity);
        var current = _draft.Copy();
        var best = _draft.Copy();
        while (WorkInRun < _workPerRun && best.Cost > _lowestCost)
        {
            _meter.Add(WorkPerRound + _problem.CallCount);
            var highestCost = current.Cost + NextTolerance();
            TakeSomeCallsOut();
            PlaceLeftOutCalls(highestCost);
            if (_draft.Cost > highestCost)
            {
                _draft.CopyFrom(current);
                continue;
            }

            current.CopyFrom(_draft);
            if (current.Cost < best.Cost)
            {
                best.CopyFrom(current);
            }
        }

        return best;
    }

    private long WorkInRun => _meter.Done - _workBeforeRun;

    private double NextTolerance()
    {
        var progress = (double)WorkInRun / _workPerRun;
        return -Math.Log(1 - _random.NextDouble()) * FirstTolerance * Math.Pow(LastTolerance / FirstTolerance, progress);
    }

    private void TakeSomeCallsOut()
    {
        var call = _random.Next(_problem.CallCount);
        if (_random.NextDouble() >= ShareOfForcedRounds || !TryForceEarlierStep(call))
        {
            TakeOutCallsAround(call);
        }
    }

    private bool TryForceEarlierStep(int call)
    {
        var end = _draft.StepsToGain(call);
        if (end == 0)
        {
            return false;
        }

        var from = _random.NextDouble() < ShareOfForcedFirstSteps ? 0 : _random.Next(end);
        var firstBerth = _random.Next(_problem.BerthCount);
        for (var i = 0; i < _problem.BerthCount; i++)
        {
            var berth = (firstBerth + i) % _problem.BerthCount;
            var step = StepSet.Next(_problem.AllowedSteps(call), berth * StepSet.Words, from);
            if (step != StepSet.None && step < end)
            {
                _draft.Force(call, berth, step);
                return true;
            }
        }

        return false;
    }

    private void TakeOutCallsAround(int call)
    {
        var center = _draft.ArrivalOf(call);
        for (var other = 0; other < _queue.Length; other++)
        {
            _queue[other] = other;
            _keys[other] = Math.Abs(_draft.ArrivalOf(other) - center) * (0.3 + _random.NextDouble());
        }

        Array.Sort(_keys, _queue);
        var count = Math.Min(_queue.Length, 1 + _random.Next(MostCallsTakenOut));
        foreach (var other in _queue.AsSpan(0, count))
        {
            if (!_draft.IsLeftOut(other))
            {
                _draft.Remove(other);
            }
        }
    }

    /// <summary>Stops early when even the best places for the remaining calls would cost more than <paramref name="highestCost"/>.</summary>
    private void PlaceLeftOutCalls(double highestCost)
    {
        var count = QueueLeftOutCalls();
        var gainInReach = 0;
        for (var i = 0; i < count; i++)
        {
            gainInReach += HighestGain(_queue[i]);
        }

        for (var i = 0; i < count && _draft.Cost - gainInReach <= highestCost; i++)
        {
            _draft.PlaceAtFirstFreeStep(_queue[i], _random);
            gainInReach -= HighestGain(_queue[i]);
        }
    }

    private int HighestGain(int call) => _problem.CostOfLeavingOut(call) - _problem.LowestCost(call);

    private int QueueLeftOutCalls()
    {
        var order = _random.Next(3);
        var count = 0;
        for (var call = 0; call < _problem.CallCount; call++)
        {
            if (_draft.IsLeftOut(call))
            {
                _queue[count] = call;
                _keys[count] = order switch
                {
                    0 => _random.NextDouble(),
                    1 => (_random.NextDouble() * 2) - _problem.PriorityOf(call),
                    _ => _problem.ArrivalAt(call, 0) + (_random.NextDouble() * TimeSpan.TicksPerDay / 2),
                };
                count++;
            }
        }

        Array.Sort(_keys, _queue, 0, count);
        return count;
    }
}
