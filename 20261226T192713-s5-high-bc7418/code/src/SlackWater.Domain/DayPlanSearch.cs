namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over whole plans. A round takes some calls out of the plan, may pin others to a chosen slot,
/// and puts the rest back one by one, each at its earliest free slot. Several independent runs come first; a last run
/// starts from the best of them and also borrows placements from the others.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int Seed = 1;
    private const long LeftOutMinutes = 4320;
    private const int RunCount = 12;

    // Effort stands in for time, which the planner may not read. One unit is roughly half a nanosecond in a Debug build.
    private const long EffortLimit = 7_000_000_000;
    private const long EffortPerCall = 400_000_000;
    private const int RoundEffort = 1100;
    private const int LookupEffort = 220;
    private const int MergeEffort = 90;

    private const double HotTemperature = 3000;
    private const double WarmTemperature = 500;
    private const double ColdTemperature = 20;
    private const int MostTakenOut = 12;
    private const int MostTakenOutBesidePinned = 5;
    private const int MostBorrowed = 8;
    private const double OrderNoise = 0.4;
    private static readonly TimeSpan WidestBorrowWindow = TimeSpan.FromHours(18);

    private readonly CandidateCall[] _calls;
    private readonly ConflictMap _conflicts;
    private readonly Occupancy _occupancy;
    private readonly Random _random = new(Seed);
    private readonly double[][] _orders;
    private readonly long _leastCost;
    private readonly int _mergeEffort;
    private readonly List<DayPlan> _runs = [];
    private readonly int[] _open;
    private readonly double[] _openKeys;
    private readonly long[] _bounds;
    private DayPlan _current;
    private DayPlan _next;
    private long _effort;

    public DayPlanSearch(CandidateCall[] calls, int berthCount)
    {
        _calls = calls;
        _conflicts = new ConflictMap(calls);
        _occupancy = new Occupancy(calls, berthCount, _conflicts, _random);
        _orders = RefillOrders(calls);
        _leastCost = Enumerable.Range(0, calls.Length).Sum(call => Cost(call, 0));
        _mergeEffort = MergeEffort + _conflicts.WordCount;
        _open = new int[calls.Length];
        _openKeys = new double[calls.Length];
        _bounds = new long[calls.Length];
        _current = new DayPlan(calls.Length);
        _next = new DayPlan(calls.Length);
    }

    public DayPlan Run()
    {
        var effort = Math.Min(EffortLimit, EffortPerCall * _calls.Length) / 2;
        for (var run = 0; run < RunCount; run++)
        {
            _runs.Add(Anneal(new DayPlan(_calls.Length), effort / RunCount, HotTemperature));
        }

        return Anneal(_runs.MinBy(plan => plan.Cost)!, effort, WarmTemperature);
    }

    private DayPlan Anneal(DayPlan start, long effort, double startTemperature)
    {
        var best = new DayPlan(_calls.Length);
        best.CopyFrom(start);
        _current.CopyFrom(start);
        var startEffort = _effort;
        while (_effort < startEffort + effort && best.Cost > _leastCost)
        {
            var progress = (double)(_effort - startEffort) / effort;
            var temperature = startTemperature * Math.Pow(ColdTemperature / startTemperature, progress);
            _next.CopyFrom(_current);
            Disturb();
            if (Refill(_current.Cost - (temperature * Math.Log(1 - _random.NextDouble()))))
            {
                (_current, _next) = (_next, _current);
                if (_current.Cost < best.Cost)
                {
                    best.CopyFrom(_current);
                }
            }
        }

        return best;
    }

    private void Disturb()
    {
        _effort += RoundEffort;
        if (_runs.Count == RunCount && _random.Next(2) == 0)
        {
            TakeOut(_random.Next(MostTakenOutBesidePinned + 1));
            Borrow(_runs[_random.Next(RunCount)]);
        }
        else if (_random.Next(2) == 0)
        {
            TakeOut(_random.Next(MostTakenOutBesidePinned + 1));
            PullForward(_random.Next(_calls.Length));
        }
        else
        {
            TakeOut(1 + _random.Next(MostTakenOut));
        }
    }

    private void TakeOut(int count)
    {
        for (var taken = 0; taken < count; taken++)
        {
            _next.Slots[_random.Next(_calls.Length)] = DayPlan.LeftOut;
        }
    }

    /// <summary>Pins calls to their slots in another plan, all close to the same moment in that plan.</summary>
    private void Borrow(DayPlan other)
    {
        var moment = PlannedArrival(other, _random.Next(_calls.Length));
        var window = _random.NextDouble() * WidestBorrowWindow;
        var wanted = 1 + _random.Next(MostBorrowed);
        var first = _random.Next(_calls.Length);
        for (var index = 0; index < _calls.Length && wanted > 0; index++)
        {
            var call = (first + index) % _calls.Length;
            var isSame = other.Slots[call] == _current.Slots[call] && other.Berths[call] == _current.Berths[call];
            if (other.Slots[call] != DayPlan.LeftOut && !isSame && (PlannedArrival(other, call) - moment).Duration() <= window)
            {
                Pin(call, other.Slots[call], other.Berths[call]);
                wanted--;
            }
        }
    }

    private DateTimeOffset PlannedArrival(DayPlan plan, int call)
    {
        var slot = plan.Slots[call];
        return slot == DayPlan.LeftOut ? _calls[call].Visit.RequestedArrival : _calls[call].Arrival(slot);
    }

    /// <summary>Pins a call to a random slot before its present one, more often than not an early one.</summary>
    private void PullForward(int call)
    {
        var present = _current.Slots[call];
        var slotCount = present == DayPlan.LeftOut ? _calls[call].Steps.Length : present;
        var berthCount = _calls[call].FreeWords.Length / _calls[call].WordCount;
        var slot = _random.Next(1 + _random.Next(slotCount));
        var berth = _random.Next(berthCount);
        if (slotCount > 0 && _calls[call].IsFree(slot, berth))
        {
            Pin(call, slot, berth);
        }
    }

    private void Pin(int call, int slot, int berth)
    {
        var conflicts = _conflicts.Of(call, slot);
        for (var other = 0; other < _calls.Length; other++)
        {
            var otherSlot = _next.Slots[other];
            if (otherSlot != DayPlan.LeftOut && _conflicts.Excludes(conflicts, other, otherSlot, _next.Berths[other] == berth))
            {
                _next.Slots[other] = DayPlan.LeftOut;
            }
        }

        _next.Place(call, slot, berth);
    }

    /// <summary>Places the open calls. Gives up as soon as the plan is sure to cost more than the limit.</summary>
    private bool Refill(double limit)
    {
        var cost = AddPlaced(out var openCount);
        openCount = KeepPlaceable(openCount, ref cost);
        if (cost > limit)
        {
            return false;
        }

        Array.Sort(_openKeys, _open, 0, openCount);
        _effort += (long)openCount * (LookupEffort + _mergeEffort);
        for (var index = 0; index < openCount; index++)
        {
            var call = _open[index];
            var (slot, berth) = _occupancy.Earliest(call);
            cost += Cost(call, slot) - _bounds[call];
            if (cost > limit)
            {
                return false;
            }

            if (slot != DayPlan.LeftOut)
            {
                _next.Place(call, slot, berth);
                _occupancy.Add(call, slot, berth);
            }
        }

        _next.Cost = cost;
        return true;
    }

    private long AddPlaced(out int openCount)
    {
        _occupancy.Clear();
        var cost = 0L;
        openCount = 0;
        for (var call = 0; call < _calls.Length; call++)
        {
            var slot = _next.Slots[call];
            if (slot == DayPlan.LeftOut)
            {
                _open[openCount++] = call;
            }
            else
            {
                _occupancy.Add(call, slot, _next.Berths[call]);
                cost += Cost(call, slot);
            }
        }

        _effort += ((_calls.Length - openCount) * (long)_mergeEffort) + (openCount * (long)LookupEffort);
        return cost;
    }

    /// <summary>Bounds the cost of each open call by its earliest slot and drops the calls that have none left.</summary>
    private int KeepPlaceable(int openCount, ref long cost)
    {
        var order = _orders[_random.Next(_orders.Length)];
        var kept = 0;
        for (var index = 0; index < openCount; index++)
        {
            var call = _open[index];
            var slot = _occupancy.Earliest(call).Slot;
            _bounds[call] = Cost(call, slot);
            cost += _bounds[call];
            if (slot != DayPlan.LeftOut)
            {
                _openKeys[kept] = order[call] + (OrderNoise * _random.NextDouble());
                _open[kept++] = call;
            }
        }

        return kept;
    }

    private long Cost(int call, int slot)
    {
        var candidate = _calls[call];
        var minutes = slot == DayPlan.LeftOut ? LeftOutMinutes : candidate.Steps[slot] * (long)CandidateFinder.Step.TotalMinutes;
        return candidate.Priority * minutes;
    }

    /// <summary>The place of each call, from 0 to 1, in several orders that each suit some harbours.</summary>
    private static double[][] RefillOrders(CandidateCall[] calls)
    {
        Func<CandidateCall, double>[] keys =
        [
            _ => 0,
            call => -call.Priority,
            call => -call.Priority / call.Visit.Stay.TotalHours,
            call => -call.Priority / Math.Sqrt(call.Visit.Stay.TotalHours),
            call => call.Visit.RequestedArrival.UtcTicks,
            call => call.Steps.Length,
        ];
        return [.. keys.Select(key =>
        {
            var sorted = calls.Select(key).Order().ToArray();
            return calls.Select(call => (double)Array.IndexOf(sorted, key(call)) / calls.Length).ToArray();
        })];
    }
}
