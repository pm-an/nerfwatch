namespace SlackWater.Domain;

/// <summary>A berth, by index, and an arrival offset.</summary>
internal readonly record struct Spot(int Berth, int Offset);

/// <summary>The offsets that the added stays placed so far rule out for one call.</summary>
internal sealed class Blocked(CallOptions call, int berthCount)
{
    private readonly OffsetMask channel = new();
    private readonly OffsetMask[] berths = [.. Enumerable.Range(0, berthCount).Select(_ => new OffsetMask())];

    public void Clear()
    {
        channel.Clear();
        foreach (var berth in berths)
        {
            berth.Clear();
        }
    }

    public void Add(CallOptions other, Spot spot)
    {
        var theirs = other.SpanAt(spot.Offset);
        var arrival = other.ArrivalTicks(spot.Offset);
        var departure = arrival + other.Stay;
        foreach (var mine in call.Spans)
        {
            BlockTransits(mine, arrival - theirs.Transit, arrival);
            BlockTransits(mine, departure, departure + theirs.Transit);
            var gap = Math.Max(mine.Turnaround, theirs.Turnaround);
            Block(berths[spot.Berth], mine, arrival - call.Stay - gap, departure + gap);
        }
    }

    public int FirstOffset(int berth) => call.Open[berth].FirstOutside(channel, berths[berth]);

    /// <summary>Rules out arrivals that would put either transit of this call on the busy period.</summary>
    private void BlockTransits(RuleSpan mine, long from, long to)
    {
        Block(channel, mine, from, to + mine.Transit);
        Block(channel, mine, from - call.Stay - mine.Transit, to - call.Stay);
    }

    /// <summary>Rules out the arrivals strictly between two moments.</summary>
    private void Block(OffsetMask mask, RuleSpan span, long after, long before)
    {
        var step = OffsetMask.Step.Ticks;
        var first = Math.Max(span.First, FloorDivide(after - call.Requested, step) + 1);
        var last = Math.Min(span.Last, FloorDivide(before - call.Requested - 1, step));
        if (first <= last)
        {
            mask.AddRange((int)first, (int)last);
        }
    }

    private static long FloorDivide(long value, long divisor) =>
        value >= 0 ? value / divisor : ((value + 1) / divisor) - 1;
}
