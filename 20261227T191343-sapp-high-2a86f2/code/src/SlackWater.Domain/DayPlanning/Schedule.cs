using SlackWater.Domain.Planning;

namespace SlackWater.Domain.DayPlanning;

/// <summary>A valid set of stays for the calls to plan. A call without a berth is left out.</summary>
internal sealed class Schedule
{
    private const int NoBerth = -1;

    private readonly CallOptions[] calls;
    private readonly Timeline channel;
    private readonly Timeline[] berths;
    private readonly int[] berthOf;
    private readonly int[] stepOf;

    public Schedule(CallOptions[] calls, int berthCount)
    {
        this.calls = calls;
        channel = new Timeline(2 * calls.Length);
        berths = [.. Enumerable.Range(0, berthCount).Select(_ => new Timeline(calls.Length))];
        berthOf = [.. calls.Select(_ => NoBerth)];
        stepOf = new int[calls.Length];
        Cost = calls.Sum(call => call.LeftOutCost);
    }

    public long Cost { get; private set; }

    /// <summary>The number of slots looked at so far.</summary>
    public long Probes { get; private set; }

    public bool IsPlaced(int call) => berthOf[call] != NoBerth;

    public int BerthOf(int call) => berthOf[call];

    public int StepOf(int call) => stepOf[call];

    /// <summary>The first slot from the given step up to the end step that suits the call. Berths are tried from the given one on.</summary>
    public bool TryFindSlot(int call, int fromStep, int endStep, int firstBerth, out int berth, out int step)
    {
        var options = calls[call];
        step = options.NextOpenStep(fromStep);
        while (step < endStep)
        {
            Probes++;
            var channelFrom = ChannelFreeFrom(options, step);
            if (channelFrom != Timeline.Free)
            {
                step = options.NextOpenStep(options.StepAfterWaitingUntil(step, channelFrom));
                continue;
            }

            var next = NextBerthStep(options, step, firstBerth, out berth);
            if (next == step)
            {
                return true;
            }

            step = next;
        }

        berth = NoBerth;
        return false;
    }

    public void Place(int call, int berth, int step)
    {
        var options = calls[call];
        var (arrival, transit) = (options.ArrivalAt(step), options.TransitAt(step));
        var departure = arrival + options.StayTicks;
        channel.Add(arrival - transit, arrival, 0);
        channel.Add(departure, departure + transit, 0);
        berths[berth].Add(arrival, departure, options.TurnaroundAt(step));
        (berthOf[call], stepOf[call]) = (berth, step);
        Cost += (step * options.CostPerStep) - options.LeftOutCost;
    }

    public void Remove(int call)
    {
        var options = calls[call];
        var step = stepOf[call];
        var arrival = options.ArrivalAt(step);
        channel.Remove(arrival - options.TransitAt(step));
        channel.Remove(arrival + options.StayTicks);
        berths[berthOf[call]].Remove(arrival);
        berthOf[call] = NoBerth;
        Cost += options.LeftOutCost - (step * options.CostPerStep);
    }

    public void CopyFrom(Schedule other)
    {
        channel.CopyFrom(other.channel);
        for (var berth = 0; berth < berths.Length; berth++)
        {
            berths[berth].CopyFrom(other.berths[berth]);
        }

        Array.Copy(other.berthOf, berthOf, berthOf.Length);
        Array.Copy(other.stepOf, stepOf, stepOf.Length);
        Cost = other.Cost;
    }

    /// <summary>The arrival from which the transit in the way leaves room, or <see cref="Timeline.Free"/>.</summary>
    private long ChannelFreeFrom(CallOptions options, int step)
    {
        var arrival = options.ArrivalAt(step);
        var transit = options.TransitAt(step);
        var entryFrom = channel.BlockedUntil(arrival - transit, arrival, 0);
        if (entryFrom != Timeline.Free)
        {
            return entryFrom + transit;
        }

        var departure = arrival + options.StayTicks;
        var exitFrom = channel.BlockedUntil(departure, departure + transit, 0);
        return exitFrom == Timeline.Free ? Timeline.Free : exitFrom - options.StayTicks;
    }

    /// <summary>The given step with a berth that is free then, or the first later step at which a berth may be free.</summary>
    private int NextBerthStep(CallOptions options, int step, int firstBerth, out int berth)
    {
        var arrival = options.ArrivalAt(step);
        var next = PlanningGrid.StepCount;
        berth = firstBerth;
        for (var tried = 0; tried < berths.Length; tried++)
        {
            var open = options.NextOpenStep(berth, step);
            if (open == step)
            {
                var freeFrom = berths[berth].BlockedUntil(arrival, arrival + options.StayTicks, options.TurnaroundAt(step));
                if (freeFrom == Timeline.Free)
                {
                    return step;
                }

                open = options.NextOpenStep(berth, options.StepAfterWaitingUntil(step, freeFrom));
            }

            next = Math.Min(next, open);
            berth = berth + 1 == berths.Length ? 0 : berth + 1;
        }

        return next;
    }
}
