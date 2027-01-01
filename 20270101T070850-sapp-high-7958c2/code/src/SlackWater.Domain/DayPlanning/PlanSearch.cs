namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Simulated annealing. It starts from the plan that gives each call its suggested slot in order of requested arrival,
/// so the result is never worse than that.
/// </summary>
internal sealed class PlanSearch
{
    // A count of steps instead of a clock keeps the plan repeatable. The most work takes about half of
    // the 10 seconds that a plan may take in a Debug build; short lists need far less to settle.
    private const long MostWork = 80_000_000;
    private const long WorkPerPairOfCalls = 150_000;
    private const int WorkPerStep = 20;

    // Relative to the average cost of a call in the first plan, so that the search suits calm and crowded harbours.
    private const double StartTemperature = 0.6;
    private const double EndTemperature = 0.08;

    private const ulong Seed = 0x9E3779B97F4A7C15;

    private readonly CallOptions[] _calls;
    private readonly Schedule _schedule;
    private readonly SearchRandom _random = new(Seed);
    private readonly Placement?[] _best;
    private int _bestCost;

    public PlanSearch(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _schedule = new Schedule(calls, berthCount);
        _best = new Placement?[calls.Length];
    }

    /// <summary>The best placement found for each call, null for a call that is left out.</summary>
    public IReadOnlyList<Placement?> Run()
    {
        PlaceInOrderOfRequest();
        Remember();
        var reshuffle = new Reshuffle(_calls, _schedule, _random);
        var workLimit = Math.Min(MostWork, WorkPerPairOfCalls * _calls.Length * _calls.Length);
        var lowestCost = _calls.Sum(call => call.CostOfLeavingOut - call.LargestGain);
        var costPerCall = (double)_bestCost / _calls.Length;
        for (var steps = 0L; _bestCost > lowestCost && Work(steps) < workLimit; steps++)
        {
            var progress = (double)Work(steps) / workLimit;
            var temperature = costPerCall * StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            var acceptedCost = _schedule.Cost - (temperature * Math.Log(_random.Fraction()));
            if (reshuffle.TryWithin(acceptedCost) && _schedule.Cost < _bestCost)
            {
                Remember();
            }
        }

        return _best;
    }

    private long Work(long steps) => _schedule.Work + (steps * (WorkPerStep + _calls.Length));

    private void PlaceInOrderOfRequest()
    {
        foreach (var call in Enumerable.Range(0, _calls.Length).OrderBy(call => _calls[call].Requested))
        {
            if (_schedule.FirstFree(call, 0, 0, double.MaxValue) is { } placement)
            {
                _schedule.Place(call, placement);
            }
        }
    }

    private void Remember()
    {
        _bestCost = _schedule.Cost;
        for (var call = 0; call < _calls.Length; call++)
        {
            _best[call] = _schedule.PlacementOf(call);
        }
    }
}
