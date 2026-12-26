namespace SlackWater.Domain;

/// <summary>
/// Takes a few calls out of the plan and places them again in another order, many times over. A slightly
/// dearer plan is sometimes kept, less often as the search goes on. The effort is counted, not timed,
/// and the random source is seeded, so the same problem always gives the same plan.
/// </summary>
internal sealed class DaySearch
{
    private const int Seed = 1;
    private const int Placements = 300_000;
    private const int MostRemoved = 16;
    private const double StartHeat = 600;
    private const double EndHeat = 10;

    private readonly DayProblem _problem;
    private readonly Random _random = new(Seed);
    private readonly int[] _calls;
    private readonly double[] _keys;
    private int _effort;

    public DaySearch(DayProblem problem)
    {
        _problem = problem;
        _calls = new int[problem.Candidates.Length];
        _keys = new double[problem.Candidates.Length];
    }

    public Schedule Run()
    {
        var current = FirstComeFirstServed();
        var best = new Schedule(_problem);
        var trial = new Schedule(_problem);
        best.CopyFrom(current);
        var lowest = _problem.Candidates.Sum(candidate => candidate.LowestCost);
        while (best.Cost > lowest && _effort < Placements)
        {
            trial.CopyFrom(current);
            var first = TakeOut(trial);
            PutBack(trial, first);
            var heat = StartHeat * Math.Pow(EndHeat / StartHeat, (double)_effort / Placements);
            if (trial.Cost <= current.Cost - (heat * Math.Log(1 - _random.NextDouble())))
            {
                (current, trial) = (trial, current);
            }

            if (current.Cost < best.Cost)
            {
                best.CopyFrom(current);
            }
        }

        return best;
    }

    private Schedule FirstComeFirstServed()
    {
        var schedule = new Schedule(_problem);
        var candidates = _problem.Candidates;
        foreach (var call in Enumerable.Range(0, candidates.Length).OrderBy(call => candidates[call].Requested))
        {
            schedule.Place(call);
        }

        return schedule;
    }

    /// <summary>Removes calls that compete around one moment, or any calls, and returns the one they are built around.</summary>
    private int TakeOut(Schedule schedule)
    {
        var target = _random.Next(_calls.Length);
        var candidate = _problem.Candidates[target];
        var placement = schedule[target];
        var reach = placement.IsPlaced ? placement.Step : DayGrid.Steps;
        var moment = candidate.Requested + (_random.Next(reach + 1) * DayGrid.StepTicks);
        var anywhere = _random.Next(4) == 0;
        var count = 0;
        for (var call = 0; call < _calls.Length; call++)
        {
            var other = schedule[call];
            if (call != target && other.IsPlaced)
            {
                var distance = Math.Min(Math.Abs(other.Arrival - moment), Math.Abs(other.Departure - moment));
                _keys[count] = _random.NextDouble() * (anywhere ? 1 : distance + candidate.Stay);
                _calls[count++] = call;
            }
        }

        Array.Sort(_keys, _calls, 0, count);
        for (var index = Math.Min(count, _random.Next(1, MostRemoved + 1)) - 1; index >= 0; index--)
        {
            schedule.Remove(_calls[index]);
        }

        if (placement.IsPlaced)
        {
            schedule.Remove(target);
        }

        return target;
    }

    private void PutBack(Schedule schedule, int first)
    {
        if (_random.Next(2) == 0)
        {
            Place(schedule, first);
        }

        var order = _random.Next(4);
        var count = 0;
        for (var call = 0; call < _calls.Length; call++)
        {
            if (!schedule[call].IsPlaced && _problem.Candidates[call].Earliest < DayGrid.Steps)
            {
                _keys[count] = Rank(_problem.Candidates[call], order);
                _calls[count++] = call;
            }
        }

        Array.Sort(_keys, _calls, 0, count);
        for (var index = 0; index < count; index++)
        {
            Place(schedule, _calls[index]);
        }
    }

    /// <summary>Lower goes first: at random, by arrival, by priority, or by priority for the time at a berth.</summary>
    private double Rank(Candidate candidate, int order) => order switch
    {
        0 => _random.NextDouble(),
        1 => candidate.Requested + (_random.NextDouble() * TimeSpan.TicksPerHour * 6),
        2 => -candidate.Call.Priority - _random.NextDouble(),
        _ => -candidate.Call.Priority * (1 + _random.NextDouble()) / Math.Sqrt(Math.Max(candidate.Stay, 1)),
    };

    private void Place(Schedule schedule, int call)
    {
        schedule.Place(call);
        _effort++;
    }
}
