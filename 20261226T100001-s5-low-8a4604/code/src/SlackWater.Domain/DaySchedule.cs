namespace SlackWater.Domain;

/// <summary>Where the added calls stand while the search moves them. Fixed stays are already excluded from the options.</summary>
internal sealed class DaySchedule
{
    private const int NotPlaced = -1;
    private const double PassOver = 0.02;
    private const double LongestBerthFirst = 0.25;
    private readonly CallOptions[] _calls;
    private readonly long _shortestTransit;
    private readonly int[] _option;
    private readonly int[] _berth;
    private readonly long[] _transitStarts;
    private readonly long[] _transitEnds;
    private readonly int[] _berthCalls;
    private readonly int[] _berthCounts;
    private int _transitCount;

    public DaySchedule(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _shortestTransit = calls.Min(call => call.Transits.Min());
        _option = new int[calls.Length];
        Array.Fill(_option, NotPlaced);
        _berth = new int[calls.Length];
        _transitStarts = new long[calls.Length * 2];
        _transitEnds = new long[calls.Length * 2];
        _berthCalls = new int[calls.Length * berthCount];
        _berthCounts = new int[berthCount];
        Cost = calls.Sum(call => call.LeftOutCost);
    }

    public long Cost { get; private set; }

    /// <summary>Counts the options looked at, so that the search can limit its effort without a clock.</summary>
    public long Work { get; private set; }

    public bool IsPlaced(int call) => _option[call] != NotPlaced;

    public Placement PlacementOf(int call) => new(_option[call], _berth[call]);

    public void CopyFrom(DaySchedule other)
    {
        Array.Copy(other._option, _option, _option.Length);
        Array.Copy(other._berth, _berth, _berth.Length);
        Array.Copy(other._transitStarts, _transitStarts, other._transitCount);
        Array.Copy(other._transitEnds, _transitEnds, other._transitCount);
        Array.Copy(other._berthCalls, _berthCalls, _berthCalls.Length);
        Array.Copy(other._berthCounts, _berthCounts, _berthCounts.Length);
        _transitCount = other._transitCount;
        Cost = other.Cost;
    }

    public void Place(int call, Placement placement)
    {
        var options = _calls[call];
        var arrival = options.Arrivals[placement.Option];
        var transit = options.Transits[placement.Option];
        _option[call] = placement.Option;
        _berth[call] = placement.Berth;
        AddTransit(arrival - transit, arrival);
        AddTransit(arrival + options.Stay, arrival + options.Stay + transit);
        _berthCalls[(placement.Berth * _calls.Length) + _berthCounts[placement.Berth]++] = call;
        Cost += options.Costs[placement.Option] - options.LeftOutCost;
    }

    public void Remove(int call)
    {
        var options = _calls[call];
        var option = _option[call];
        var arrival = options.Arrivals[option];
        RemoveTransit(arrival - options.Transits[option]);
        RemoveTransit(arrival + options.Stay);
        var berth = _berth[call];
        var first = berth * _calls.Length;
        var last = first + --_berthCounts[berth];
        _berthCalls[Array.IndexOf(_berthCalls, call, first)] = _berthCalls[last];
        _option[call] = NotPlaced;
        Cost += options.LeftOutCost - options.Costs[option];
    }

    /// <summary>
    /// Places the call at its earliest free option. Now and then it passes over a free one or starts at the
    /// longest berth, because always taking the first would keep some good plans out of reach.
    /// </summary>
    public void PlaceEarliest(int call, Random random)
    {
        var options = _calls[call];
        var option = NextChannelGap(options, 0);
        while (option < options.Count)
        {
            var berths = options.Berths[option];
            var longestFirst = berths.Length > 1 && random.NextDouble() < LongestBerthFirst;
            for (var index = 0; index < berths.Length; index++)
            {
                Work++;
                var placement = new Placement(option, berths[longestFirst ? berths.Length - 1 - index : index]);
                if (IsBerthFree(options, placement) && random.NextDouble() >= PassOver)
                {
                    Place(call, placement);
                    return;
                }
            }

            option = NextChannelGap(options, option + 1);
        }
    }

    public bool Conflicts(int call, Placement placement, int other)
    {
        var options = _calls[call];
        var others = _calls[other];
        var arrival = options.Arrivals[placement.Option];
        var transit = options.Transits[placement.Option];
        var otherArrival = others.Arrivals[_option[other]];
        var otherTransit = others.Transits[_option[other]];
        return (_berth[other] == placement.Berth && IsTooClose(options, placement.Option, other))
            || TransitsMeet(arrival, transit, otherArrival, otherTransit)
            || TransitsMeet(arrival, transit, otherArrival + others.Stay + otherTransit, otherTransit)
            || TransitsMeet(arrival + options.Stay + transit, transit, otherArrival, otherTransit)
            || TransitsMeet(arrival + options.Stay + transit, transit, otherArrival + others.Stay + otherTransit, otherTransit);
    }

    private static bool TransitsMeet(long end, long transit, long otherEnd, long otherTransit) =>
        end - transit < otherEnd && otherEnd - otherTransit < end;

    private int NextChannelGap(CallOptions options, int option)
    {
        var inbound = 0;
        var outbound = 0;
        var previousTransit = 0L;
        while (option < options.Count)
        {
            Work++;
            var arrival = options.Arrivals[option];
            var transit = options.Transits[option];
            var departure = arrival + options.Stay;
            if (transit != previousTransit)
            {
                inbound = FirstTransitEndingAfter(arrival - transit, 0);
                outbound = inbound;
                previousTransit = transit;
            }

            inbound = FirstTransitEndingAfter(arrival - transit, inbound);
            if (inbound < _transitCount && _transitStarts[inbound] < arrival)
            {
                option = Math.Max(option + 1, options.FirstFrom(_transitEnds[inbound] + _shortestTransit));
                continue;
            }

            outbound = FirstTransitEndingAfter(departure, outbound);
            if (outbound < _transitCount && _transitStarts[outbound] < departure + transit)
            {
                option = Math.Max(option + 1, options.FirstFrom(_transitEnds[outbound] - options.Stay));
                continue;
            }

            return option;
        }

        return option;
    }

    private int FirstTransitEndingAfter(long moment, int from)
    {
        while (from < _transitCount && _transitEnds[from] <= moment)
        {
            from++;
        }

        return from;
    }

    private bool IsBerthFree(CallOptions options, Placement placement)
    {
        var first = placement.Berth * _calls.Length;
        var end = first + _berthCounts[placement.Berth];
        for (var index = first; index < end; index++)
        {
            if (IsTooClose(options, placement.Option, _berthCalls[index]))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsTooClose(CallOptions options, int option, int other)
    {
        var others = _calls[other];
        var otherOption = _option[other];
        var arrival = options.Arrivals[option];
        var otherArrival = others.Arrivals[otherOption];
        var turnaround = Math.Max(options.Turnarounds[option], others.Turnarounds[otherOption]);
        return arrival < otherArrival + others.Stay + turnaround && otherArrival < arrival + options.Stay + turnaround;
    }

    private void AddTransit(long start, long end)
    {
        var index = FirstTransitEndingAfter(start, 0);
        Array.Copy(_transitStarts, index, _transitStarts, index + 1, _transitCount - index);
        Array.Copy(_transitEnds, index, _transitEnds, index + 1, _transitCount - index);
        _transitStarts[index] = start;
        _transitEnds[index] = end;
        _transitCount++;
    }

    private void RemoveTransit(long start)
    {
        var index = Array.IndexOf(_transitStarts, start, 0, _transitCount);
        _transitCount--;
        Array.Copy(_transitStarts, index + 1, _transitStarts, index, _transitCount - index);
        Array.Copy(_transitEnds, index + 1, _transitEnds, index, _transitCount - index);
    }
}

internal readonly record struct Placement(int Option, int Berth);
