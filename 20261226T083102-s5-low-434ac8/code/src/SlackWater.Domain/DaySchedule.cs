namespace SlackWater.Domain;

/// <summary>The waiting calls placed so far, and where another one still fits between them.</summary>
internal sealed class DaySchedule
{
    public const int LeftOut = -1;

    private readonly CallOptions[] _calls;
    private readonly int[] _option;
    private readonly int[] _berth;
    private readonly long[] _transitStarts;
    private readonly long[] _transitEnds;
    private readonly BerthStays[] _stays;
    private readonly long[] _blockedUntil;
    private int _transitCount;

    public DaySchedule(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _option = new int[calls.Length];
        Array.Fill(_option, LeftOut);
        _berth = new int[calls.Length];
        _transitStarts = new long[2 * calls.Length];
        _transitEnds = new long[2 * calls.Length];
        _stays = [.. Enumerable.Range(0, berthCount).Select(_ => new BerthStays(calls.Length))];
        _blockedUntil = new long[berthCount];
    }

    /// <summary>Search steps taken so far: a measure of effort that is the same on every machine.</summary>
    public long Work { get; private set; }

    public int OptionOf(int call) => _option[call];

    public int BerthOf(int call) => _berth[call];

    public void Place(int call, int option, int berth)
    {
        var options = _calls[call];
        var arrival = options.Arrivals[option];
        var departure = arrival + options.Stay;
        var transit = options.Transits[option];
        _option[call] = option;
        _berth[call] = berth;
        AddTransit(arrival - transit, arrival);
        AddTransit(departure, departure + transit);
        _stays[berth].Add(call, arrival, departure, options.Turnarounds[option]);
    }

    public void Remove(int call)
    {
        var options = _calls[call];
        var option = _option[call];
        var arrival = options.Arrivals[option];
        var departure = arrival + options.Stay;
        RemoveTransit(arrival - options.Transits[option], arrival);
        RemoveTransit(departure, departure + options.Transits[option]);
        _stays[_berth[call]].Remove(call);
        _option[call] = LeftOut;
    }

    /// <summary>
    /// Places the call at its earliest free slot among the first options, passing over a free slot with the given chance.
    /// Leaves it out when there is none.
    /// </summary>
    public void PlaceEarliest(int call, int optionCount, Random random, double skipChance)
    {
        var options = _calls[call];
        var option = 0;
        var sameRulesEnd = 0;
        var inbound = 0;
        var outbound = 0;
        var transit = 0L;
        while (option < optionCount)
        {
            Work++;
            if (option >= sameRulesEnd)
            {
                sameRulesEnd = options.SameRulesEnds[option];
                transit = options.Transits[option];
                inbound = 0;
                outbound = 0;
                Array.Clear(_blockedUntil);
            }

            var arrival = options.Arrivals[option];
            var departure = arrival + options.Stay;
            long retry;
            if (IsChannelBusy(ref inbound, arrival - transit, arrival))
            {
                retry = _transitEnds[inbound] + transit;
            }
            else if (IsChannelBusy(ref outbound, departure, departure + transit))
            {
                retry = _transitEnds[outbound] - options.Stay;
            }
            else if (FreeBerth(options, option, random, skipChance) is var berth and >= 0)
            {
                Place(call, option, berth);
                return;
            }
            else
            {
                retry = Math.Max(NextBerthRelease(options, option), arrival + 1);
            }

            option = Math.Min(options.FirstFrom(retry), sameRulesEnd);
        }
    }

    /// <summary>When busy, moves to the last transit before the next gap that a transit fits in.</summary>
    private bool IsChannelBusy(ref int next, long from, long to)
    {
        var starts = _transitStarts;
        var ends = _transitEnds;
        var count = _transitCount;
        var index = next;
        while (index < count && ends[index] <= from)
        {
            index++;
        }

        var isBusy = index < count && starts[index] < to;
        while (isBusy && index + 1 < count && starts[index + 1] - ends[index] < to - from)
        {
            index++;
        }

        next = index;
        return isBusy;
    }

    private int FreeBerth(CallOptions options, int option, Random random, double skipChance)
    {
        foreach (var berth in options.Berths[option])
        {
            if (!IsBlocked(berth, options, option) && random.NextDouble() >= skipChance)
            {
                return berth;
            }
        }

        return LeftOut;
    }

    /// <summary>The first moment at which a berth that suits the vessel is not occupied.</summary>
    private long NextBerthRelease(CallOptions options, int option)
    {
        var release = long.MaxValue;
        foreach (var berth in options.SuitableBerths)
        {
            if (!IsBlocked(berth, options, option))
            {
                return options.Arrivals[option];
            }

            release = Math.Min(release, _blockedUntil[berth]);
        }

        return release;
    }

    private bool IsBlocked(int berth, CallOptions options, int option)
    {
        var arrival = options.Arrivals[option];
        if (arrival >= _blockedUntil[berth])
        {
            _blockedUntil[berth] = _stays[berth].BlockedUntil(arrival, arrival + options.Stay, options.Turnarounds[option]);
        }

        return arrival < _blockedUntil[berth];
    }

    private void AddTransit(long from, long to)
    {
        var index = _transitCount;
        while (index > 0 && _transitEnds[index - 1] > to)
        {
            index--;
        }

        Array.Copy(_transitStarts, index, _transitStarts, index + 1, _transitCount - index);
        Array.Copy(_transitEnds, index, _transitEnds, index + 1, _transitCount - index);
        _transitStarts[index] = from;
        _transitEnds[index] = to;
        _transitCount++;
    }

    private void RemoveTransit(long from, long to)
    {
        var index = Array.IndexOf(_transitEnds, to, 0, _transitCount);
        while (_transitStarts[index] != from)
        {
            index++;
        }

        _transitCount--;
        Array.Copy(_transitStarts, index + 1, _transitStarts, index, _transitCount - index);
        Array.Copy(_transitEnds, index + 1, _transitEnds, index, _transitCount - index);
    }

    private sealed class BerthStays(int capacity)
    {
        private readonly int[] _calls = new int[capacity];
        private readonly long[] _arrivals = new long[capacity];
        private readonly long[] _departures = new long[capacity];
        private readonly long[] _turnarounds = new long[capacity];
        private int _count;

        public void Add(int call, long arrival, long departure, long turnaround)
        {
            _calls[_count] = call;
            _arrivals[_count] = arrival;
            _departures[_count] = departure;
            _turnarounds[_count] = turnaround;
            _count++;
        }

        public void Remove(int call)
        {
            var index = Array.IndexOf(_calls, call, 0, _count);
            _count--;
            _calls[index] = _calls[_count];
            _arrivals[index] = _arrivals[_count];
            _departures[index] = _departures[_count];
            _turnarounds[index] = _turnarounds[_count];
        }

        /// <summary>The end of a conflict with a stay already here, or zero when the berth is free.</summary>
        public long BlockedUntil(long arrival, long departure, long turnaround)
        {
            for (var index = 0; index < _count; index++)
            {
                // Each of the two ships must keep the turnaround of the rules at its own arrival.
                var gap = Math.Max(turnaround, _turnarounds[index]);
                if (_arrivals[index] < departure + gap && arrival < _departures[index] + gap)
                {
                    return _departures[index] + gap;
                }
            }

            return 0;
        }
    }
}
