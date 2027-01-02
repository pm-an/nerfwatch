namespace SlackWater.Domain;

internal enum InsertionOrder
{
    Random,
    Priority,
    Requested,
    Density,
    Regret,
}

/// <summary>
/// Completes a plan: puts the calls still out into it one by one, each at its earliest step that
/// keeps clear of those already placed.
/// </summary>
internal sealed class Scheduler
{
    private const int OtherBerthPercent = 8;
    private const int BlockEffort = 4;

    private readonly Candidate[] candidates;
    private readonly ulong[][] blocked;
    private readonly List<int> pending = [];
    private readonly List<int> placed = [];
    private readonly double[] keys;
    private readonly int[] steps;
    private readonly Random random;

    public Scheduler(Candidate[] candidates, int berthCount, Random random)
    {
        this.candidates = candidates;
        this.random = random;
        blocked = [.. candidates.Select(_ => new ulong[(berthCount + 1) * StepMask.Words])];
        keys = new double[candidates.Length];
        steps = new int[berthCount];
    }

    /// <summary>Effort spent so far, in place of a clock: comparing two calls counts four, scanning a berth one.</summary>
    public long Work { get; private set; }

    public void Complete(Placement[] plan, InsertionOrder order)
    {
        Collect(plan);
        foreach (var index in pending)
        {
            Array.Clear(blocked[index]);
            foreach (var other in placed)
            {
                Block(index, other, plan[other]);
            }
        }

        SetKeys(order);
        while (pending.Count > 0)
        {
            var at = order == InsertionOrder.Regret ? MostRegretted() : LargestKey();
            var index = pending[at];
            pending[at] = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            var placement = Choose(index);
            if (placement.IsPlaced)
            {
                plan[index] = placement;
                foreach (var waiting in pending)
                {
                    Block(waiting, index, placement);
                }
            }
        }
    }

    private void Collect(Placement[] plan)
    {
        pending.Clear();
        placed.Clear();
        for (var index = 0; index < plan.Length; index++)
        {
            if (plan[index].IsPlaced)
            {
                placed.Add(index);
            }
            else if (candidates[index].Berths.Length > 0)
            {
                pending.Add(index);
            }
        }
    }

    private void SetKeys(InsertionOrder order)
    {
        foreach (var index in pending)
        {
            var candidate = candidates[index];
            var noise = random.NextDouble();
            keys[index] = order switch
            {
                InsertionOrder.Priority => candidate.Call.Priority * (0.5 + noise),
                InsertionOrder.Requested => -(candidate.Requested + (noise * 12 * TimeSpan.TicksPerHour)),
                InsertionOrder.Density => candidate.Call.Priority * (0.3 + noise) / Math.Max(1, candidate.Stay),
                _ => noise,
            };
        }
    }

    private int LargestKey()
    {
        var best = 0;
        for (var at = 1; at < pending.Count; at++)
        {
            if (keys[pending[at]] > keys[pending[best]])
            {
                best = at;
            }
        }

        return best;
    }

    /// <summary>The call that loses most when it does not get its best berth.</summary>
    private int MostRegretted()
    {
        var best = 0;
        var most = -1.0;
        for (var at = 0; at < pending.Count; at++)
        {
            var regret = Regret(pending[at]) * (0.8 + (0.4 * random.NextDouble()));
            if (regret > most)
            {
                most = regret;
                best = at;
            }
        }

        return best;
    }

    private long Regret(int index)
    {
        var candidate = candidates[index];
        var first = int.MaxValue;
        var second = int.MaxValue;
        foreach (var berth in candidate.Berths)
        {
            var step = FreeStep(index, berth);
            if (step >= 0 && step < first)
            {
                (first, second) = (step, first);
            }
            else if (step >= 0 && step < second)
            {
                second = step;
            }
        }

        if (first == int.MaxValue)
        {
            return 0;
        }

        var otherwise = second == int.MaxValue ? DayPlanCost.LeftOutMinutes : second * ArrivalSteps.StepMinutes;
        return (long)candidate.Call.Priority * (otherwise - (first * ArrivalSteps.StepMinutes) + 1);
    }

    /// <summary>The earliest berth, ties broken at random; now and then another one, to leave that one free.</summary>
    private Placement Choose(int index)
    {
        var candidate = candidates[index];
        var earliest = int.MaxValue;
        var ties = 0;
        var options = 0;
        var chosen = Placement.None;
        foreach (var berth in candidate.Berths)
        {
            var step = FreeStep(index, berth);
            if (step < 0)
            {
                continue;
            }

            steps[options++] = berth;
            if (step < earliest)
            {
                earliest = step;
                ties = 0;
            }

            if (step == earliest && random.Next(++ties) == 0)
            {
                chosen = new Placement(berth, step);
            }
        }

        if (options > 1 && random.Next(100) < OtherBerthPercent)
        {
            var berth = steps[random.Next(options)];
            chosen = new Placement(berth, FreeStep(index, berth));
        }

        return chosen;
    }

    private int FreeStep(int index, int berth)
    {
        Work++;
        return StepMask.FirstFree(candidates[index].Open, blocked[index], berth);
    }

    /// <summary>Closes the steps of one call that would clash with a placed call, in the channel or at its berth.</summary>
    private void Block(int index, int other, Placement placement)
    {
        Work += BlockEffort;
        var candidate = candidates[index];
        var placedCall = candidates[other];
        var placedSegment = placedCall.SegmentAt(placement.Step);
        var arrival = placedCall.Arrival(placement.Step);
        var departure = arrival + placedCall.Stay;
        var transit = placedSegment.Transit;
        var mask = blocked[index];
        var berthAt = (placement.Berth + 1) * StepMask.Words;

        foreach (var segment in candidate.Segments)
        {
            // Each bound pair is the open span of arrivals in which one of my transits overlaps one of theirs.
            var own = segment.Transit;
            var stay = candidate.Stay;
            Forbid(mask, 0, candidate, segment, arrival - transit, arrival + own);
            Forbid(mask, 0, candidate, segment, departure, departure + transit + own);
            Forbid(mask, 0, candidate, segment, arrival - transit - stay - own, arrival - stay);
            Forbid(mask, 0, candidate, segment, departure - stay - own, departure + transit - stay);

            var turnaround = Math.Max(segment.Turnaround, placedSegment.Turnaround);
            Forbid(mask, berthAt, candidate, segment, arrival - stay - turnaround, departure + turnaround);
        }
    }

    private static void Forbid(ulong[] mask, int offset, Candidate candidate, Segment segment, long after, long before)
    {
        var from = Math.Max(segment.From, FloorDivide(after - candidate.Requested) + 1);
        var to = Math.Min(segment.To, -FloorDivide(candidate.Requested - before) - 1);
        if (from <= to)
        {
            StepMask.Add(mask, offset, (int)from, (int)to);
        }
    }

    private static long FloorDivide(long ticks)
    {
        var steps = ticks / ArrivalSteps.Ticks;
        return ticks < 0 && steps * ArrivalSteps.Ticks != ticks ? steps - 1 : steps;
    }
}
