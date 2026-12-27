namespace SlackWater.Domain;

internal readonly record struct Placement(int Step, int Berth)
{
    public static readonly Placement LeftOut = new(CallOptions.StepCount, 0);

    public bool IsPlanned => Step < CallOptions.StepCount;
}

/// <summary>The calls placed so far. Placed calls never break a rule against each other.</summary>
internal sealed class DaySchedule
{
    private readonly CallOptions[] _calls;
    private readonly Placement[] _placements;
    private readonly List<int>[] _callsAtBerth;
    private readonly int _shortestTransit;
    private readonly int _shortestTurnaround;

    // Per minute, the end of the transit that has the channel, or 0 when the channel is free.
    private readonly int[] _channel;

    public DaySchedule(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _placements = new Placement[calls.Length];
        Array.Fill(_placements, Placement.LeftOut);
        _callsAtBerth = [.. Enumerable.Range(0, berthCount).Select(_ => new List<int>())];
        _shortestTransit = calls.Min(call => call.Transit.Min());
        _shortestTurnaround = calls.Min(call => call.Turnaround.Min());
        var lastDeparture = calls.Max(call => call.DepartureRoundedUp) + (CallOptions.StepCount * CallOptions.StepMinutes);
        _channel = new int[lastDeparture + calls.Max(call => call.Transit.Max())];
    }

    /// <summary>The number of looks at the channel or a berth, as a measure of time.</summary>
    public long Probes { get; private set; }

    public Placement this[int call] => _placements[call];

    public long Cost(int call) => _calls[call].Cost(_placements[call].Step);

    public Placement[] Copy() => [.. _placements];

    /// <summary>
    /// Places a call at its first free slot before the step limit, or leaves it out. Free slots are passed over with
    /// the given chance.
    /// </summary>
    public void PlaceFirstFree(int call, int stepLimit, Random random, double skipChance)
    {
        var options = _calls[call];
        var nextOnAnyBerth = options.Next;
        var nextOnBerths = options.NextOnBerth;
        var step = nextOnAnyBerth[0];
        while (step < stepLimit)
        {
            Probes++;
            var afterTransits = StepAfterTransits(options, step);
            if (afterTransits > step)
            {
                step = nextOnAnyBerth[afterTransits];
                continue;
            }

            var next = CallOptions.StepCount;
            for (var berth = 0; berth < nextOnBerths.Length; berth++)
            {
                var nextOnBerth = nextOnBerths[berth];
                var free = nextOnBerth[step];
                if (free == step)
                {
                    Probes++;
                    var afterStays = StepAfterStays(options, berth, step);
                    if (afterStays == step && (skipChance == 0 || random.NextDouble() >= skipChance))
                    {
                        Place(call, new Placement(step, berth));
                        return;
                    }

                    free = nextOnBerth[Math.Max(afterStays, step + 1)];
                }

                next = Math.Min(next, free);
            }

            step = next;
        }
    }

    public void Place(int call, Placement placement)
    {
        _placements[call] = placement;
        if (placement.IsPlanned)
        {
            _callsAtBerth[placement.Berth].Add(call);
            MarkTransits(call, placement.Step, true);
        }
    }

    public void Remove(int call)
    {
        var placement = _placements[call];
        if (placement.IsPlanned)
        {
            _callsAtBerth[placement.Berth].Remove(call);
            MarkTransits(call, placement.Step, false);
            _placements[call] = Placement.LeftOut;
        }
    }

    private void MarkTransits(int call, int step, bool busy)
    {
        var options = _calls[call];
        var offset = step * CallOptions.StepMinutes;
        var transit = options.Transit[step];
        Mark(options.Arrival + offset - transit, options.ArrivalRoundedUp + offset, busy);
        Mark(options.Departure + offset, options.DepartureRoundedUp + offset + transit, busy);
    }

    private void Mark(int from, int to, bool busy) => Array.Fill(_channel, busy ? to : 0, from, to - from);

    /// <summary>The step itself when both transits are free, otherwise the first step that can be past the conflict.</summary>
    private int StepAfterTransits(CallOptions options, int step)
    {
        var offset = step * CallOptions.StepMinutes;
        var transit = options.Transit[step];
        var arrival = options.Arrival;
        var busyUntil = BusyUntil(arrival + offset - transit, options.ArrivalRoundedUp + offset);
        if (busyUntil > 0)
        {
            return StepFrom(busyUntil + _shortestTransit - arrival, step);
        }

        var departure = options.Departure;
        busyUntil = BusyUntil(departure + offset, options.DepartureRoundedUp + offset + transit);
        return busyUntil > 0 ? StepFrom(busyUntil - departure, step) : step;
    }

    // No transit is shorter than the stride, so none can hide between two looks.
    private int BusyUntil(int from, int to)
    {
        var channel = _channel;
        var stride = _shortestTransit;
        for (var minute = from; minute < to; minute += stride)
        {
            var busyUntil = channel[minute];
            if (busyUntil > 0)
            {
                return busyUntil;
            }
        }

        return channel[to - 1];
    }

    /// <summary>The step itself when the berth is free, otherwise the first step that can be past the conflict.</summary>
    private int StepAfterStays(CallOptions options, int berth, int step)
    {
        var offset = step * CallOptions.StepMinutes;
        var arrival = options.Arrival + offset;
        var departure = options.DepartureRoundedUp + offset;
        var turnaround = options.Turnaround[step];
        foreach (var other in _callsAtBerth[berth])
        {
            var otherOptions = _calls[other];
            var otherStep = _placements[other].Step;
            var otherOffset = otherStep * CallOptions.StepMinutes;
            var gap = Math.Max(turnaround, otherOptions.Turnaround[otherStep]);
            var otherDeparture = otherOptions.DepartureRoundedUp + otherOffset;
            if (otherOptions.Arrival + otherOffset < departure + gap && otherDeparture + gap > arrival)
            {
                return StepFrom(otherDeparture + _shortestTurnaround - options.Arrival, step);
            }
        }

        return step;
    }

    private static int StepFrom(int minutes, int current) =>
        Math.Clamp((minutes + CallOptions.StepMinutes - 1) / CallOptions.StepMinutes, current + 1, CallOptions.StepCount);
}
