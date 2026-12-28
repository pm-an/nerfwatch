namespace SlackWater.Domain.DayPlanning;

internal readonly record struct Place(int Berth, int Step)
{
    public static readonly Place None = new(-1, 0);

    public bool IsPlaced => Berth >= 0;
}

/// <summary>The added stays of a plan in the making. Its rules between two added stays mirror <see cref="HarbourModel"/>.</summary>
internal sealed class Schedule
{
    private readonly CallOptions[] _calls;
    private readonly Place[] _places;
    private readonly VisitTimes[] _times;
    private readonly int[] _placed;
    private readonly int[] _position;
    private readonly ulong[] _channel = new ulong[SlotSet.Words];
    private readonly ulong[] _berths;
    private int _count;

    public Schedule(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _places = [.. calls.Select(_ => Place.None)];
        _times = new VisitTimes[calls.Length];
        _placed = new int[calls.Length];
        _position = new int[calls.Length];
        _berths = new ulong[berthCount * SlotSet.Words];
        Cost = calls.Sum(call => LeftOutCost(call));
    }

    public long Cost { get; private set; }

    /// <summary>Stays looked at so far: the measure of effort that replaces a clock.</summary>
    public long Work { get; private set; }

    public Place PlaceOf(int call) => _places[call];

    public long ArrivalOf(int call) => _places[call].IsPlaced ? _times[call].Arrival : _calls[call].Requested;

    public Place[] Snapshot() => [.. _places];

    /// <summary>The earliest free step of a call on each berth it can use; the step count where there is none.</summary>
    public void FindEarliest(int call, int[] steps)
    {
        var options = _calls[call];
        BlockFor(options);
        for (var index = 0; index < options.Berths.Length; index++)
        {
            var berth = options.Berths[index];
            steps[index] = SlotSet.FirstFree(options.Allowed[berth], _channel, _berths, berth * SlotSet.Words, ArrivalSteps.Count);
        }
    }

    public void Put(int call, Place place)
    {
        var options = _calls[call];
        var segment = Array.Find(options.Segments, segment => place.Step <= segment.Last);
        var arrival = options.Requested + place.Step * ArrivalSteps.Step.Ticks;
        _times[call] = new VisitTimes(arrival, arrival + options.Stay, segment.Transit, segment.Turnaround);
        _places[call] = place;
        _position[call] = _count;
        _placed[_count++] = call;
        Cost += StepCost(options, place.Step) - LeftOutCost(options);
    }

    public void Remove(int call)
    {
        var options = _calls[call];
        Cost += LeftOutCost(options) - StepCost(options, _places[call].Step);
        var last = _placed[--_count];
        _placed[_position[call]] = last;
        _position[last] = _position[call];
        _places[call] = Place.None;
    }

    private static long StepCost(CallOptions call, int step) => call.Priority * (long)(step * ArrivalSteps.Step.TotalMinutes);

    private static long LeftOutCost(CallOptions call) => call.Priority * (long)DayPlanCost.LeftOutMinutes;

    private void BlockFor(CallOptions call)
    {
        Array.Clear(_channel);
        Array.Clear(_berths);
        var earliest = call.Requested - call.LongestTransit;
        var latest = call.Requested + ArrivalSteps.Horizon.Ticks + call.Stay + call.LongestTransit;
        Work += _count + 4;

        for (var index = 0; index < _count; index++)
        {
            var other = _times[_placed[index]];
            var reach = Math.Max(other.Transit, Math.Max(other.Turnaround, call.LongestTurnaround));
            if (other.Arrival - reach >= latest || other.Departure + reach <= earliest)
            {
                continue;
            }

            var berth = _places[_placed[index]].Berth * SlotSet.Words;
            foreach (var segment in call.Segments)
            {
                Block(call, segment, other, berth);
            }
        }
    }

    private void Block(CallOptions call, Segment segment, VisitTimes other, int berth)
    {
        var turnaround = Math.Max(segment.Turnaround, other.Turnaround);
        Exclude(_berths, berth, call, segment, other.Arrival - call.Stay - turnaround, other.Departure + turnaround);
        BlockTransit(call, segment, other.Inbound);
        BlockTransit(call, segment, other.Outbound);
    }

    private void BlockTransit(CallOptions call, Segment segment, Interval transit)
    {
        Exclude(_channel, 0, call, segment, transit.Start, transit.End + segment.Transit);
        Exclude(_channel, 0, call, segment, transit.Start - call.Stay - segment.Transit, transit.End - call.Stay);
    }

    /// <summary>Blocks the steps of the segment whose arrival lies strictly between the two moments.</summary>
    private static void Exclude(ulong[] set, int offset, CallOptions call, Segment segment, long after, long before)
    {
        var step = ArrivalSteps.Step.Ticks;
        var from = after - call.Requested;
        var to = before - call.Requested;
        var first = from < 0 ? segment.First : (int)Math.Max(segment.First, from / step + 1);
        var last = to <= 0 ? -1 : (int)Math.Min(segment.Last, (to - 1) / step);
        if (first <= last)
        {
            SlotSet.AddRange(set, offset, first, last);
        }
    }
}
