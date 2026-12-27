namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Simulated annealing that takes a few calls out of the schedule and puts them back in another
/// order. It is bounded by work done and seeded, so the same input gives the same plan.
/// </summary>
internal sealed class ScheduleSearch
{
    private const long WorkBudget = 40_000_000;
    private const double StartTemperature = 2000;
    private const double EndTemperature = 20;
    private const double BlinkChance = 0.02;
    private const double ForceChance = 0.3;
    private const int LargestRuin = 14;
    private const int Seed = 20270301;

    private readonly IReadOnlyList<CallOptions> _calls;
    private readonly Schedule _schedule;
    private readonly Random _random = new(Seed);
    private readonly int[] _placeable;
    private readonly long _lowestPossibleCost;

    public ScheduleSearch(IReadOnlyList<CallOptions> calls, int berthCount)
    {
        _calls = calls;
        _schedule = new Schedule(calls, berthCount);
        _placeable = [.. Enumerable.Range(0, calls.Count).Where(call => calls[call].OpenCount > 0)];
        _lowestPossibleCost = calls.Sum(LowestCost);
    }

    public Placement?[] Run()
    {
        foreach (var call in _placeable.OrderBy(call => _calls[call].Call.Visit.RequestedArrival))
        {
            _schedule.TryInsert(call, _random, blink: 0);
        }

        var best = _schedule.Snapshot();
        var bestCost = _schedule.Cost;
        var start = _schedule.Work;
        while (bestCost > _lowestPossibleCost && _schedule.Work - start < WorkBudget)
        {
            var current = _schedule.Snapshot();
            var currentCost = _schedule.Cost;
            Rebuild();
            if (_schedule.Cost < bestCost)
            {
                best = _schedule.Snapshot();
                bestCost = _schedule.Cost;
            }
            else if (!Accepts(_schedule.Cost - currentCost, (_schedule.Work - start) / (double)WorkBudget))
            {
                _schedule.Restore(current);
            }
        }

        return best;
    }

    private static long LowestCost(CallOptions call)
    {
        var earliest = call.Options
            .SelectMany(rules => rules.Berths)
            .Select(berth => berth.Open.FirstFrom(0))
            .DefaultIfEmpty(-1)
            .Min();
        return earliest < 0 ? call.LeftOutCost : call.CostAt(earliest);
    }

    private bool Accepts(long worsening, double progress)
    {
        var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
        return worsening <= -temperature * Math.Log(1 - _random.NextDouble());
    }

    private void Rebuild()
    {
        if (_random.NextDouble() < ForceChance)
        {
            _schedule.Force(_placeable[_random.Next(_placeable.Length)], _random);
        }
        else
        {
            foreach (var call in PickRuin(2 + _random.Next(LargestRuin - 1)))
            {
                _schedule.Remove(call);
            }
        }

        int[] missing = [.. _placeable.Where(call => _schedule[call] is null)];
        Order(missing);
        foreach (var call in missing)
        {
            _schedule.TryInsert(call, _random, BlinkChance);
        }
    }

    /// <summary>Calls that are likely to compete with each other: close in time, on one berth, or any.</summary>
    private IEnumerable<int> PickRuin(int size)
    {
        var anchor = _calls[_placeable[_random.Next(_placeable.Length)]].Call.Visit.RequestedArrival.UtcTicks;
        int[] placed = [.. _placeable.Where(call => _schedule[call] is not null)];
        _random.Shuffle(placed);
        switch (_random.Next(5))
        {
            case 0:
                return placed.Take(size);
            case 1 when placed.Length > 0:
                var berth = _schedule[placed[0]]?.Berth;
                return placed.Where(call => _schedule[call]?.Berth == berth).OrderBy(Distance).Take(size);
            default:
                return placed.OrderBy(Distance).Take(size);
        }

        long Distance(int call) => Math.Abs((_schedule[call]?.Moored.Start ?? 0) - anchor);
    }

    private void Order(int[] calls)
    {
        _random.Shuffle(calls);
        switch (_random.Next(5))
        {
            case 0:
                SortBy(calls, call => -call.Call.Priority);
                break;
            case 1:
                SortBy(calls, call => call.Call.Visit.RequestedArrival.UtcTicks);
                break;
            case 2:
                SortBy(calls, call => call.OpenCount);
                break;
            case 3:
                SortBy(calls, call => (double)call.Call.Visit.Stay.Ticks / call.Call.Priority);
                break;
        }
    }

    /// <summary>A stable sort, so that equal calls keep their shuffled order.</summary>
    private void SortBy<TKey>(int[] calls, Func<CallOptions, TKey> key)
    {
        int[] sorted = [.. calls.OrderBy(call => key(_calls[call]))];
        sorted.CopyTo(calls, 0);
    }
}
