namespace SlackWater.Domain;

/// <summary>
/// Anneals a set of separate plans, then keeps joining the early part of one with the late part of another.
/// The tides split the period into parts that hardly touch, so good halves tend to make a good whole.
/// The search ends after a fixed amount of work, which keeps it repeatable without a clock.
/// </summary>
internal sealed class DaySearch
{
    private const int Seed = 1;
    private const int PlanCount = 60;
    private const int JoinCount = 1000;
    private const long FirstWork = 2_000_000;
    private const long JoinWork = 600_000;

    // Temperatures are costs, so they count priority times steps.
    private const double FirstHot = 300;
    private const double FirstCold = 100;
    private const double JoinHot = 40;
    private const double JoinCold = 20;

    private readonly Random _random = new(Seed);
    private readonly DaySchedule _schedule;
    private readonly DayAnnealing _annealing;
    private readonly int[] _conflicts;

    public DaySearch(DaySchedule schedule)
    {
        _schedule = schedule;
        _annealing = new DayAnnealing(schedule, _random);
        _conflicts = new int[schedule.CallCount];
    }

    public DayPlan Run()
    {
        var plans = new List<DayPlan>();
        for (var index = 0; index < PlanCount; index++)
        {
            _schedule.Clear();
            plans.Add(_annealing.Improve(FirstHot, FirstCold, FirstWork));
        }

        for (var join = 0; join < JoinCount; join++)
        {
            Join(plans[_random.Next(PlanCount)], plans[_random.Next(PlanCount)]);
            var joined = _annealing.Improve(JoinHot, JoinCold, JoinWork);
            var dearest = plans.MaxBy(plan => plan.Cost)!;
            if (joined.Cost < dearest.Cost && plans.TrueForAll(plan => plan.Cost != joined.Cost))
            {
                plans[plans.IndexOf(dearest)] = joined;
            }
        }

        return plans.MinBy(plan => plan.Cost)!;
    }

    private void Join(DayPlan early, DayPlan late)
    {
        _schedule.Clear();
        var cut = _schedule.ArrivalStep(_random.Next(_schedule.CallCount)) + _random.Next(DayOpenings.StepCount / 2);
        TakeOver(early, arrival => arrival < cut);
        TakeOver(late, arrival => arrival >= cut);
    }

    private void TakeOver(DayPlan plan, Predicate<int> isWanted)
    {
        for (var call = 0; call < _schedule.CallCount; call++)
        {
            if (_schedule.IsPlanned(call) || !plan.Placements[call].IsPlanned)
            {
                continue;
            }

            _schedule.Place(call, plan.Placements[call]);
            if (!isWanted(_schedule.ArrivalStep(call)) || _schedule.FindConflicts(call, _conflicts) > 0)
            {
                _schedule.Remove(call);
            }
        }
    }
}
