namespace SlackWater.Domain.Planning;

/// <summary>
/// The added stays of one plan, with the search for a free slot among them. The channel and berth rules are restated
/// here in ticks, because asking the checker step by step is far too slow for a search.
/// </summary>
internal sealed class Schedule
{
    private static readonly long StepTicks = VisitPlanner.Step.Ticks;

    private readonly Candidate[] candidates;
    private readonly int[] berthOf;
    private readonly int[] stepOf;
    private readonly long[] arrivals;
    private readonly long[] transits;
    private readonly long[] turnarounds;
    private readonly int[] placed;
    private readonly StepSet channelFree = new();
    private int count;

    public Schedule(Candidate[] candidates)
    {
        this.candidates = candidates;
        var size = candidates.Length;
        berthOf = new int[size];
        stepOf = new int[size];
        arrivals = new long[size];
        transits = new long[size];
        turnarounds = new long[size];
        placed = new int[size];
        Array.Fill(berthOf, -1);
        Cost = candidates.Sum(candidate => (long)candidate.Call.Priority * DayPlanCost.LeftOutMinutes);
    }

    public long Cost { get; private set; }

    /// <summary>A measure of the search done so far, which stands in for a clock.</summary>
    public long Work { get; private set; }

    public bool IsPlaced(int call) => berthOf[call] >= 0;

    public int BerthOf(int call) => berthOf[call];

    public int StepOf(int call) => stepOf[call];

    public long AnchorOf(int call) => IsPlaced(call) ? arrivals[call] : candidates[call].Requested;

    public static long CostOf(int priority, int step) => priority * (long)step * (long)VisitPlanner.Step.TotalMinutes;

    public void CopyFrom(Schedule other)
    {
        other.berthOf.CopyTo(berthOf, 0);
        other.stepOf.CopyTo(stepOf, 0);
        other.arrivals.CopyTo(arrivals, 0);
        other.transits.CopyTo(transits, 0);
        other.turnarounds.CopyTo(turnarounds, 0);
        other.placed.CopyTo(placed, 0);
        count = other.count;
        Cost = other.Cost;
    }

    public void Remove(int call)
    {
        if (!IsPlaced(call))
        {
            return;
        }

        var index = Array.IndexOf(placed, call, 0, count);
        placed[index] = placed[--count];
        Cost += LeftOutCost(call) - CostOf(candidates[call].Call.Priority, stepOf[call]);
        berthOf[call] = -1;
    }

    /// <summary>Places a call at the earliest free step, on the first berth in the given order that has it.</summary>
    public void Insert(int call, ReadOnlySpan<int> berthOrder, int skippedBerth = -1)
    {
        var candidate = candidates[call];
        FindChannelTimes(candidate);
        var best = StepSet.Count;
        var bestBerth = -1;
        foreach (var berth in berthOrder)
        {
            if (berth != skippedBerth && candidate.Open[berth] is { } open)
            {
                var step = Earliest(candidate, open, berth, best);
                if (step < best)
                {
                    best = step;
                    bestBerth = berth;
                }
            }
        }

        Work += count + 8;
        if (bestBerth >= 0)
        {
            Place(call, bestBerth, best);
        }
    }

    /// <summary>Puts a call at a step the fixed harbour allows and takes out the calls in its way.</summary>
    public void Force(int call, int berth, int step)
    {
        Remove(call);
        var candidate = candidates[call];
        var segment = candidate.SegmentAt(step);
        var arrival = candidate.Arrival(step);
        var times = TicksTimes.Of(arrival, candidate.Stay, segment.Transit);
        for (var index = count - 1; index >= 0; index--)
        {
            var other = placed[index];
            var theirs = TicksTimes.Of(arrivals[other], candidates[other].Stay, transits[other]);
            var gap = Math.Max(segment.Turnaround, turnarounds[other]);
            if ((berthOf[other] == berth && times.Arrival < theirs.Departure + gap && theirs.Arrival < times.Departure + gap)
                || times.SharesChannelWith(theirs))
            {
                Remove(other);
            }
        }

        Work += 8;
        Place(call, berth, step);
    }

    private long LeftOutCost(int call) => (long)candidates[call].Call.Priority * DayPlanCost.LeftOutMinutes;

    private void Place(int call, int berth, int step)
    {
        var segment = candidates[call].SegmentAt(step);
        berthOf[call] = berth;
        stepOf[call] = step;
        arrivals[call] = candidates[call].Arrival(step);
        transits[call] = segment.Transit;
        turnarounds[call] = segment.Turnaround;
        placed[count++] = call;
        Cost += CostOf(candidates[call].Call.Priority, step) - LeftOutCost(call);
    }

    /// <summary>Marks the steps whose way in and way out overlap no transit of an added stay.</summary>
    private void FindChannelTimes(Candidate candidate)
    {
        channelFree.Fill();
        var from = candidate.Requested - candidate.LongestTransit;
        var until = candidate.Requested + (StepSet.Count * StepTicks) + candidate.Stay + candidate.LongestTransit;
        for (var index = 0; index < count; index++)
        {
            var other = placed[index];
            var arrival = arrivals[other];
            var inbound = arrival - transits[other];
            var departure = arrival + candidates[other].Stay;
            var outbound = departure + transits[other];
            if (inbound < until && from < arrival)
            {
                KeepTransitsApart(candidate, inbound, arrival);
            }

            if (departure < until && from < outbound)
            {
                KeepTransitsApart(candidate, departure, outbound);
            }
        }
    }

    /// <summary>Removes the arrivals whose way in or way out would overlap the transit from start to end.</summary>
    private void KeepTransitsApart(Candidate candidate, long start, long end)
    {
        var requested = candidate.Requested;
        var stay = candidate.Stay;
        foreach (var segment in candidate.Segments)
        {
            var transit = segment.Transit;
            RemoveBetween(segment, start - requested, end + transit - requested);
            RemoveBetween(segment, start - stay - transit - requested, end - stay - requested);
        }
    }

    /// <summary>Removes the steps of a segment that lie strictly between two times after the requested arrival.</summary>
    private void RemoveBetween(in Segment segment, long after, long before)
    {
        var first = after < 0 ? 0 : (after / StepTicks) + 1;
        var last = before <= 0 ? -1 : (before - 1) / StepTicks;
        if (first < segment.First)
        {
            first = segment.First;
        }

        if (last > segment.Last)
        {
            last = segment.Last;
        }

        if (first <= last)
        {
            channelFree.Remove((int)first, (int)last);
        }
    }

    private int Earliest(Candidate candidate, StepSet open, int berth, int limit)
    {
        var step = open.FirstCommon(channelFree, 0);
        while (step < limit)
        {
            var free = FirstAfterBerthStays(candidate, berth, step);
            if (free == step)
            {
                return step;
            }

            step = open.FirstCommon(channelFree, free);
        }

        return limit;
    }

    /// <summary>The step itself when the berth is free then, otherwise the first step after the stay in the way.</summary>
    private int FirstAfterBerthStays(Candidate candidate, int berth, int step)
    {
        var arrival = candidate.Arrival(step);
        var turnaround = candidate.SegmentAt(step).Turnaround;
        for (var index = 0; index < count; index++)
        {
            var other = placed[index];
            if (berthOf[other] != berth)
            {
                continue;
            }

            var gap = Math.Max(turnaround, turnarounds[other]);
            var clearAt = arrivals[other] + candidates[other].Stay + gap;
            if (arrival < clearAt && arrivals[other] < arrival + candidate.Stay + gap)
            {
                return (int)Math.Min(StepSet.Count, (clearAt - candidate.Requested + StepTicks - 1) / StepTicks);
            }
        }

        return step;
    }
}
