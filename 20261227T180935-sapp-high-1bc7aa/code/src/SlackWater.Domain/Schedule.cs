namespace SlackWater.Domain;

/// <summary>A place in the plan: a berth by index and a number of 5-minute steps after the requested arrival.</summary>
internal readonly record struct Place(int Berth, int Step);

/// <summary>The berths to try and their order: so many from the first one on, starting over after the last.</summary>
internal readonly record struct BerthTurns(int First, int Count);

/// <summary>A day plan under construction. Only valid plans can be built with it.</summary>
internal sealed class Schedule
{
    private readonly CallOptions[] _calls;
    private readonly Place?[] _places;
    private readonly Bookings _channel;
    private readonly Bookings[] _berths;

    public Schedule(CallOptions[] calls, int berthCount, long widestTurnaround)
    {
        _calls = calls;
        _places = new Place?[calls.Length];
        _channel = new Bookings(calls.Length * 2, 0);
        _berths = [.. Enumerable.Range(0, berthCount).Select(_ => new Bookings(calls.Length, widestTurnaround))];
        Cost = calls.Sum(call => DayPlanCost.LeftOut(call.Call.Priority));
    }

    public int Cost { get; private set; }

    public Place? PlaceOf(int call) => _places[call];

    /// <summary>The first free place from the given step on. When several berths are free at that step, the first in turn wins.</summary>
    public Place? EarliestPlace(int call, int step, BerthTurns berths)
    {
        var options = _calls[call];
        var next = options.NextOpenStep(step);
        while (next < ArrivalSteps.Count)
        {
            var passable = NextStepInChannel(options, next);
            if (passable == next)
            {
                var place = NextPlaceAtBerth(options, next, berths);
                if (place.Step == next)
                {
                    return place;
                }

                passable = place.Step;
            }

            next = options.NextOpenStep(passable);
        }

        return null;
    }

    /// <summary>The next step at which a transit of the call would join up with one already planned, or the step count when there is none.</summary>
    public int NextJoinedStep(int call, int step)
    {
        var options = _calls[call];
        var arrival = options.ArrivalAt(step);
        var transit = options.Transit(step);
        var inbound = _channel.NextTouch(arrival - transit, transit);
        var outbound = _channel.NextTouch(arrival + options.Stay, transit);
        var wait = Math.Min(inbound - (arrival - transit), outbound - (arrival + options.Stay));
        return Math.Min(ArrivalSteps.Count, step + (int)Math.Clamp(wait / ArrivalSteps.Length.Ticks, 1, ArrivalSteps.Count));
    }

    public void Add(int call, Place place)
    {
        var options = _calls[call];
        var arrival = options.ArrivalAt(place.Step);
        var departure = arrival + options.Stay;
        var transit = options.Transit(place.Step);
        _channel.Add(arrival - transit, arrival, 0);
        _channel.Add(departure, departure + transit, 0);
        _berths[place.Berth].Add(arrival, departure, options.Turnaround(place.Step));
        _places[call] = place;
        Cost += options.CostAt(place.Step) - DayPlanCost.LeftOut(options.Call.Priority);
    }

    public void Remove(int call)
    {
        if (_places[call] is not { } place)
        {
            return;
        }

        var options = _calls[call];
        var arrival = options.ArrivalAt(place.Step);
        _channel.Remove(arrival - options.Transit(place.Step));
        _channel.Remove(arrival + options.Stay);
        _berths[place.Berth].Remove(arrival);
        _places[call] = null;
        Cost += DayPlanCost.LeftOut(options.Call.Priority) - options.CostAt(place.Step);
    }

    public void CopyFrom(Schedule other)
    {
        Array.Copy(other._places, _places, _places.Length);
        _channel.CopyFrom(other._channel);
        for (var berth = 0; berth < _berths.Length; berth++)
        {
            _berths[berth].CopyFrom(other._berths[berth]);
        }

        Cost = other.Cost;
    }

    /// <summary>The first step at which a berth is open and not taken, whatever the channel does.</summary>
    private Place NextPlaceAtBerth(CallOptions options, int step, BerthTurns berths)
    {
        var earliest = new Place(berths.First, ArrivalSteps.Count);
        for (var turn = 0; turn < berths.Count && earliest.Step > step; turn++)
        {
            var berth = (berths.First + turn) % _berths.Length;
            var next = options.NextOpenStep(berth, step);
            while (next < earliest.Step)
            {
                var arrival = options.ArrivalAt(next);
                var free = _berths[berth].FreeFrom(arrival, arrival + options.Stay, options.Turnaround(next));
                if (free == arrival)
                {
                    earliest = new Place(berth, next);
                }
                else
                {
                    next = options.NextOpenStep(berth, options.StepAfter(next, free));
                }
            }
        }

        return earliest;
    }

    /// <summary>The step itself when both transits are free, otherwise the first step that could be.</summary>
    private int NextStepInChannel(CallOptions options, int step)
    {
        var arrival = options.ArrivalAt(step);
        var departure = arrival + options.Stay;
        var transit = options.Transit(step);
        var inbound = _channel.FreeFrom(arrival - transit, arrival, 0) + transit;
        var free = inbound == arrival ? _channel.FreeFrom(departure, departure + transit, 0) - options.Stay : inbound;
        return free == arrival ? step : options.StepAfter(step, free);
    }
}
