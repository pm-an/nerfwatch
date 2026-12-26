namespace SlackWater.Domain;

/// <summary>A valid plan under construction: which calls are placed, where and when. Calls and berths are indexes, times are ticks.</summary>
internal sealed class DaySchedule
{
    private const long StepTicks = DayPlanLimits.StepTicks;

    private readonly long[] _requested;
    private readonly long[] _priorities;
    private readonly long[] _stays;
    private readonly ArrivalWindow[][] _windows;
    private readonly long[] _largestSavings;
    private readonly ArrivalWindow?[] _chosenWindows;
    private readonly int[] _chosenBerths;
    private readonly long[] _arrivals;
    private readonly ChannelTimeline _channel;
    private readonly BerthTimeline[] _berths;

    public DaySchedule(IReadOnlyList<PlaceableCall> calls, int berthCount)
    {
        _requested = [.. calls.Select(call => call.Visit.RequestedArrival.UtcTicks)];
        _priorities = [.. calls.Select(call => (long)call.Priority)];
        _stays = [.. calls.Select(call => call.Visit.Stay.Ticks)];
        _windows = [.. calls.Select(call => call.Windows)];
        _largestSavings = [.. calls.Select((call, index) => LeftOutCost(index) - DelayCost(index, call.Windows[0].First))];
        _chosenWindows = new ArrivalWindow?[calls.Count];
        _chosenBerths = new int[calls.Count];
        _arrivals = new long[calls.Count];
        _channel = new ChannelTimeline(2 * calls.Count);
        _berths = [.. Enumerable.Range(0, berthCount).Select(_ => new BerthTimeline(calls.Count))];
        Cost = Enumerable.Range(0, calls.Count).Sum(LeftOutCost);
        LowestCost = Cost - _largestSavings.Sum();
    }

    public long Cost { get; private set; }

    /// <summary>The cost if no call stood in the way of another.</summary>
    public long LowestCost { get; }

    public bool IsPlaced(int call) => _chosenWindows[call] is not null;

    public int Berth(int call) => _chosenBerths[call];

    public long Arrival(int call) => _arrivals[call];

    public long Departure(int call) => _arrivals[call] + _stays[call];

    public long CostOf(int call) => IsPlaced(call) ? DelayCost(call, _arrivals[call]) : LeftOutCost(call);

    /// <summary>The most that placing the call can take off the cost.</summary>
    public long LargestSaving(int call) => _largestSavings[call];

    public void CopyFrom(DaySchedule other)
    {
        Array.Copy(other._chosenWindows, _chosenWindows, _chosenWindows.Length);
        Array.Copy(other._chosenBerths, _chosenBerths, _chosenBerths.Length);
        Array.Copy(other._arrivals, _arrivals, _arrivals.Length);
        _channel.CopyFrom(other._channel);
        for (var berth = 0; berth < _berths.Length; berth++)
        {
            _berths[berth].CopyFrom(other._berths[berth]);
        }

        Cost = other.Cost;
    }

    public void Remove(int call)
    {
        var arrival = _arrivals[call];
        _channel.Remove(arrival - _chosenWindows[call]!.Transit);
        _channel.Remove(arrival + _stays[call]);
        _berths[_chosenBerths[call]].Remove(arrival);
        _chosenWindows[call] = null;
        Cost += LeftOutCost(call) - DelayCost(call, arrival);
    }

    /// <summary>
    /// Places the call at its earliest free arrival, passing over a free berth with the given chance. Leaves it out when nothing is free.
    /// </summary>
    public void PlaceEarliest(int call, Random random, double skipChance)
    {
        var stay = _stays[call];
        foreach (var window in _windows[call])
        {
            var last = window.Last;
            var transit = window.Transit;
            var turnaround = window.Turnaround;
            var berths = window.Berths;
            var arrival = _channel.FirstClear(window.First, last, stay, transit);
            while (arrival <= last)
            {
                var next = long.MaxValue;
                foreach (var berth in berths)
                {
                    var free = _berths[berth].FreeFrom(arrival, stay, turnaround);
                    if (free > arrival)
                    {
                        next = free < next ? free : next;
                    }
                    else if (random.NextDouble() >= skipChance)
                    {
                        Place(call, window, berth, arrival);
                        return;
                    }
                }

                if (next > last)
                {
                    break;
                }

                arrival += (next - arrival + StepTicks - 1) / StepTicks * StepTicks;
                arrival = _channel.FirstClear(arrival, last, stay, transit);
            }
        }
    }

    /// <summary>Whether a placed call stands in the way of the given visit of another call.</summary>
    public bool Blocks(int placed, int call, ArrivalWindow window, int berth, long arrival)
    {
        var departure = arrival + _stays[call];
        var transit = window.Transit;
        var other = _chosenWindows[placed]!;
        var otherArrival = _arrivals[placed];
        var otherDeparture = otherArrival + _stays[placed];
        var gap = Math.Max(window.Turnaround, other.Turnaround);
        return Overlap(arrival - transit, arrival, otherArrival - other.Transit, otherArrival)
            || Overlap(arrival - transit, arrival, otherDeparture, otherDeparture + other.Transit)
            || Overlap(departure, departure + transit, otherArrival - other.Transit, otherArrival)
            || Overlap(departure, departure + transit, otherDeparture, otherDeparture + other.Transit)
            || (_chosenBerths[placed] == berth && Overlap(arrival - gap, departure + gap, otherArrival, otherDeparture));
    }

    private static bool Overlap(long from, long to, long otherFrom, long otherTo) => from < otherTo && otherFrom < to;

    private void Place(int call, ArrivalWindow window, int berth, long arrival)
    {
        var departure = arrival + _stays[call];
        _channel.Add(arrival - window.Transit, arrival);
        _channel.Add(departure, departure + window.Transit);
        _berths[berth].Add(arrival, departure, window.Turnaround);
        _chosenWindows[call] = window;
        _chosenBerths[call] = berth;
        _arrivals[call] = arrival;
        Cost += DelayCost(call, arrival) - LeftOutCost(call);
    }

    private long DelayCost(int call, long arrival) =>
        _priorities[call] * ((arrival - _requested[call]) / TimeSpan.TicksPerMinute);

    private long LeftOutCost(int call) => _priorities[call] * DayPlanLimits.LeftOutMinutes;
}
