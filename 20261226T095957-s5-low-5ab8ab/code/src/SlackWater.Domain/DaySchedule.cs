namespace SlackWater.Domain;

/// <summary>The calls placed so far, with the channel and berth time they take from each other.</summary>
internal sealed class DaySchedule
{
    private readonly CallOptions[] _calls;
    private readonly int[] _option;
    private readonly int[] _berth;
    private readonly long[] _arrivals;
    private readonly long[] _departures;
    private readonly long[] _turnarounds;
    private readonly long[] _transitStarts;
    private readonly long[] _transitEnds;
    private readonly int[][] _berthCalls;
    private readonly int[] _berthSizes;
    private int _transitCount;

    public DaySchedule(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _option = new int[calls.Length];
        _berth = new int[calls.Length];
        Array.Fill(_option, Placement.LeftOutOption);
        _arrivals = new long[calls.Length];
        _departures = new long[calls.Length];
        _turnarounds = new long[calls.Length];
        _transitStarts = new long[calls.Length * 2];
        _transitEnds = new long[calls.Length * 2];
        _berthCalls = [.. Enumerable.Range(0, berthCount).Select(_ => new int[calls.Length])];
        _berthSizes = new int[berthCount];
    }

    /// <summary>Loop steps taken by <see cref="FindFirst"/>: a measure of effort that does not depend on a clock.</summary>
    public long Effort { get; private set; }

    public Placement this[int call] => new(_option[call], _berth[call]);

    public long Cost(int call) => _option[call] == Placement.LeftOutOption ? _calls[call].LeftOutCost : _calls[call].Costs[_option[call]];

    public long Arrival(int call) => _option[call] == Placement.LeftOutOption ? _calls[call].Requested : _calls[call].Arrivals[_option[call]];

    public void Place(int call, Placement placement)
    {
        _option[call] = placement.Option;
        _berth[call] = placement.Berth;
        if (placement.Option == Placement.LeftOutOption)
        {
            return;
        }

        var options = _calls[call];
        var arrival = options.Arrivals[placement.Option];
        var transit = options.Transits[placement.Option];
        var departure = arrival + options.Stay;
        _arrivals[call] = arrival;
        _departures[call] = departure;
        _turnarounds[call] = options.Turnarounds[placement.Option];
        AddTransit(arrival - transit, arrival);
        AddTransit(departure, departure + transit);
        _berthCalls[placement.Berth][_berthSizes[placement.Berth]++] = call;
    }

    public void Remove(int call)
    {
        if (_option[call] == Placement.LeftOutOption)
        {
            return;
        }

        RemoveTransit(_arrivals[call]);
        RemoveTransit(_departures[call] + _calls[call].Transits[_option[call]]);
        var atBerth = _berthCalls[_berth[call]];
        var last = --_berthSizes[_berth[call]];
        atBerth[Array.IndexOf(atBerth, call)] = atBerth[last];
        _option[call] = Placement.LeftOutOption;
    }

    /// <summary>Whether a placed call stands in the way of another call taking a slot.</summary>
    public bool Conflicts(int call, Placement slot, int placed)
    {
        var options = _calls[call];
        var arrival = options.Arrivals[slot.Option];
        var transit = options.Transits[slot.Option];
        var departure = arrival + options.Stay;
        var otherArrival = _arrivals[placed];
        var otherDeparture = _departures[placed];
        var otherTransit = _calls[placed].Transits[_option[placed]];
        var gap = Math.Max(options.Turnarounds[slot.Option], _turnarounds[placed]);
        return (_berth[placed] == slot.Berth && arrival < otherDeparture + gap && otherArrival - gap < departure)
            || TransitsOverlap(arrival - transit, transit, otherArrival - otherTransit, otherTransit)
            || TransitsOverlap(arrival - transit, transit, otherDeparture, otherTransit)
            || TransitsOverlap(departure, transit, otherArrival - otherTransit, otherTransit)
            || TransitsOverlap(departure, transit, otherDeparture, otherTransit);
    }

    /// <summary>
    /// The first free slot, from an option onwards, of a call that is not placed. It is left out when that slot costs too much.
    /// With several free berths the one at or after <paramref name="berthOffset"/> in the order of preference is taken.
    /// </summary>
    public Placement FindFirst(int call, int from, long maxCost, int berthOffset)
    {
        var options = _calls[call];
        var arrivals = options.Arrivals;
        var costs = options.Costs;
        var transits = options.Transits;
        var stay = options.Stay;
        var inbound = 0;
        var outbound = 0;
        var option = from;
        while (option < arrivals.Length && costs[option] <= maxCost)
        {
            Effort++;
            var arrival = arrivals[option];
            var transit = transits[option];
            var departure = arrival + stay;
            inbound = FirstTransitEndingAfter(arrival - transit, inbound);
            outbound = FirstTransitEndingAfter(departure, outbound);
            var freeFrom = 0L;
            if (inbound < _transitCount && _transitStarts[inbound] < arrival)
            {
                freeFrom = _transitEnds[inbound] + transit;
            }

            if (outbound < _transitCount && _transitStarts[outbound] < departure + transit)
            {
                freeFrom = Math.Max(freeFrom, _transitEnds[outbound] - stay);
            }

            if (freeFrom == 0)
            {
                var berth = FreeBerth(options, option, berthOffset, out freeFrom);
                if (berth >= 0)
                {
                    return new Placement(option, berth);
                }
            }

            // Stops where another version of the rules starts: a shorter transit there may fit earlier.
            option++;
            while (option < arrivals.Length && arrivals[option] < freeFrom && transits[option] == transit)
            {
                option++;
            }
        }

        return Placement.LeftOut;
    }

    private static bool TransitsOverlap(long start, long length, long otherStart, long otherLength) =>
        start < otherStart + otherLength && otherStart < start + length;

    private int FirstTransitEndingAfter(long moment, int index)
    {
        var ends = _transitEnds;
        var count = _transitCount;
        while (index > 0 && ends[index - 1] > moment)
        {
            index--;
        }

        while (index < count && ends[index] <= moment)
        {
            index++;
        }

        return index;
    }

    /// <summary>A free berth, or -1 with a moment before which this call finds none.</summary>
    private int FreeBerth(CallOptions options, int option, int offset, out long freeFrom)
    {
        var arrival = options.Arrivals[option];
        var departure = arrival + options.Stay;
        var turnaround = options.Turnarounds[option];
        var berths = options.Berths[option];
        freeFrom = long.MaxValue;
        for (var index = 0; index < berths.Length; index++)
        {
            var berth = berths[(index + offset) % berths.Length];
            var berthFree = BerthFreeFrom(berth, arrival, departure, turnaround);
            if (berthFree == 0)
            {
                return berth;
            }

            if (berthFree < freeFrom)
            {
                freeFrom = berthFree;
            }
        }

        if (berths.Length < options.BerthCount)
        {
            freeFrom = 0;
        }

        return -1;
    }

    /// <summary>Zero when the berth is free for this stay, otherwise a moment before which it is not.</summary>
    private long BerthFreeFrom(int berth, long arrival, long departure, long turnaround)
    {
        var atBerth = _berthCalls[berth];
        var size = _berthSizes[berth];
        for (var index = 0; index < size; index++)
        {
            var other = atBerth[index];
            var gap = _turnarounds[other];
            if (gap < turnaround)
            {
                gap = turnaround;
            }

            if (arrival < _departures[other] + gap && _arrivals[other] - gap < departure)
            {
                // The other call's own turnaround counts whichever rules apply to this one.
                return _departures[other] + _turnarounds[other];
            }
        }

        return 0;
    }

    private void AddTransit(long start, long end)
    {
        var index = _transitCount;
        while (index > 0 && _transitEnds[index - 1] > end)
        {
            index--;
        }

        Array.Copy(_transitStarts, index, _transitStarts, index + 1, _transitCount - index);
        Array.Copy(_transitEnds, index, _transitEnds, index + 1, _transitCount - index);
        _transitStarts[index] = start;
        _transitEnds[index] = end;
        _transitCount++;
    }

    private void RemoveTransit(long end)
    {
        var index = Array.IndexOf(_transitEnds, end);
        _transitCount--;
        Array.Copy(_transitStarts, index + 1, _transitStarts, index, _transitCount - index);
        Array.Copy(_transitEnds, index + 1, _transitEnds, index, _transitCount - index);
    }
}
