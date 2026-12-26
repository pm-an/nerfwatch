namespace SlackWater.Domain;

/// <summary>The added stays, held so that the next free slot of a call is quick to find.</summary>
internal sealed class HarbourTraffic(CallOptions[] calls, int berthCount)
{
    /// <summary>Measured: adding a stay and taking it out again takes as long as five looks.</summary>
    private const int WorkPerPlacement = 5;

    private readonly Placement[] placements = [.. Enumerable.Repeat(Placement.LeftOut, calls.Length)];
    private readonly long[] arrivals = new long[calls.Length];
    private readonly long[] departures = new long[calls.Length];
    private readonly long[] turnarounds = new long[calls.Length];
    private readonly long[] transitFrom = new long[2 * calls.Length];
    private readonly long[] transitTo = new long[2 * calls.Length];
    private readonly int[] transitCall = new int[2 * calls.Length];
    private readonly List<int>[] berthCalls = [.. Enumerable.Range(0, berthCount).Select(_ => new List<int>(calls.Length))];
    private readonly int[] ready = new int[berthCount];
    private int transitCount;
    private int tieBreak;

    /// <summary>The work done so far. One unit is one look at a berth or the channel, which takes about as long everywhere.</summary>
    public long Work { get; private set; }

    public Placement this[int call] => placements[call];

    public Placement[] Snapshot() => [.. placements];

    public void Add(int call, Placement placement)
    {
        var options = calls[call];
        var arrival = options.ArrivalAt(placement.Step);
        var departure = arrival + options.StayTicks;
        var transit = options.Transits[placement.Step];
        Work += WorkPerPlacement;
        placements[call] = placement;
        arrivals[call] = arrival;
        departures[call] = departure;
        turnarounds[call] = options.Turnarounds[placement.Step];
        berthCalls[placement.Berth].Add(call);
        AddTransit(call, arrival - transit, arrival);
        AddTransit(call, departure, departure + transit);
    }

    public void Remove(int call)
    {
        berthCalls[placements[call].Berth].Remove(call);
        placements[call] = Placement.LeftOut;
        RemoveTransit(call);
        RemoveTransit(call);
    }

    /// <summary>
    /// The first free slot from one step up to and including another, or left out when there is none. Berths take turns
    /// to win a tie, so that a search which asks again also meets the other ones.
    /// </summary>
    public Placement FirstFree(int call, int from, int last)
    {
        var options = calls[call];
        Array.Clear(ready);
        RaiseReady(options, from);
        tieBreak++;
        var clearStep = -1;
        while (true)
        {
            var berth = EarliestReady(options.Berths, last);
            if (berth < 0)
            {
                return Placement.LeftOut;
            }

            var step = ready[berth];
            if (step != clearStep)
            {
                var next = NextInChannel(options, step);
                if (next > step)
                {
                    RaiseReady(options, next);
                    continue;
                }

                clearStep = step;
            }

            var free = NextAtBerth(options, berth, step);
            if (free == step)
            {
                return new Placement(berth, step);
            }

            ready[berth] = options.NextFree[berth][free];
        }
    }

    /// <summary>Collects the calls that would have to give way to this placement.</summary>
    public void FindConflicts(int call, Placement placement, List<int> conflicts)
    {
        var options = calls[call];
        var arrival = options.ArrivalAt(placement.Step);
        var departure = arrival + options.StayTicks;
        var transit = options.Transits[placement.Step];
        conflicts.Clear();
        foreach (var other in berthCalls[placement.Berth])
        {
            if (BerthClash(other, arrival, departure, options.Turnarounds[placement.Step]))
            {
                conflicts.Add(other);
            }
        }

        AddTransitConflicts(arrival - transit, arrival, conflicts);
        AddTransitConflicts(departure, departure + transit, conflicts);
    }

    private void AddTransitConflicts(long from, long to, List<int> conflicts)
    {
        for (var index = FirstTransitEndingAfter(from); index < transitCount && transitFrom[index] < to; index++)
        {
            if (!conflicts.Contains(transitCall[index]))
            {
                conflicts.Add(transitCall[index]);
            }
        }
    }

    private void RaiseReady(CallOptions options, int next)
    {
        var free = options.NextFree;
        foreach (var berth in options.Berths)
        {
            if (ready[berth] <= next)
            {
                ready[berth] = free[berth][next];
            }
        }
    }

    private int EarliestReady(int[] berths, int last)
    {
        var earliest = last + 1;
        var best = -1;
        var index = tieBreak % berths.Length;
        for (var count = berths.Length; count > 0; count--)
        {
            var berth = berths[index];
            if (ready[berth] < earliest)
            {
                best = berth;
                earliest = ready[berth];
            }

            index = index + 1 == berths.Length ? 0 : index + 1;
        }

        return best;
    }

    /// <summary>The step itself when the berth is free, otherwise the first step that may clear a ship in the way.</summary>
    private int NextAtBerth(CallOptions options, int berth, int step)
    {
        Work++;
        var arrival = options.ArrivalAt(step);
        var departure = arrival + options.StayTicks;
        var turnaround = options.Turnarounds[step];
        foreach (var other in berthCalls[berth])
        {
            if (BerthClash(other, arrival, departure, turnaround))
            {
                return options.StepAfter(step, departures[other] + Math.Max(turnaround, turnarounds[other]));
            }
        }

        return step;
    }

    /// <summary>Both ships must find the turnaround of their own rules respected, so the longer one counts.</summary>
    private bool BerthClash(int other, long arrival, long departure, long turnaround)
    {
        var gap = Math.Max(turnaround, turnarounds[other]);
        return arrivals[other] < departure + gap && arrival - gap < departures[other];
    }

    /// <summary>The step itself when both transits are free, otherwise the first step that may clear the transit in the way.</summary>
    private int NextInChannel(CallOptions options, int step)
    {
        Work++;
        var arrival = options.ArrivalAt(step);
        var transit = options.Transits[step];
        var inbound = FirstTransitEndingAfter(arrival - transit);
        if (inbound < transitCount && transitFrom[inbound] < arrival)
        {
            return options.StepAfter(step, transitTo[inbound] + transit);
        }

        var departure = arrival + options.StayTicks;
        var outbound = FirstTransitEndingAfter(departure);
        return outbound < transitCount && transitFrom[outbound] < departure + transit
            ? options.StepAfter(step, transitTo[outbound] - options.StayTicks)
            : step;
    }

    private int FirstTransitEndingAfter(long moment)
    {
        var low = 0;
        var high = transitCount;
        while (low < high)
        {
            var middle = (low + high) >> 1;
            if (transitTo[middle] > moment)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }

    private void AddTransit(int call, long from, long to)
    {
        var index = FirstTransitEndingAfter(from);
        Shift(index, index + 1, transitCount - index);
        transitFrom[index] = from;
        transitTo[index] = to;
        transitCall[index] = call;
        transitCount++;
    }

    private void RemoveTransit(int call)
    {
        var index = Array.IndexOf(transitCall, call, 0, transitCount);
        Shift(index + 1, index, transitCount - index - 1);
        transitCount--;
    }

    private void Shift(int source, int target, int count)
    {
        Array.Copy(transitFrom, source, transitFrom, target, count);
        Array.Copy(transitTo, source, transitTo, target, count);
        Array.Copy(transitCall, source, transitCall, target, count);
    }
}
