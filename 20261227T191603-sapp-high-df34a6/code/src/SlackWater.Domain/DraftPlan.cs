namespace SlackWater.Domain;

/// <summary>A day plan under construction, in which stays can be placed and taken out again.</summary>
internal sealed class DraftPlan
{
    /// <summary>What it takes to place a call, in tried steps.</summary>
    private const int WorkPerPlacement = 14;

    private static readonly long StepTicks = ArrivalSearch.Step.Ticks;

    private readonly CallOptions[] calls;
    private readonly OccupiedTimes channel;
    private readonly OccupiedTimes[] berths;
    private readonly int[] cursors;
    private readonly int[] steps;
    private readonly int[] berthOf;

    public DraftPlan(CallOptions[] calls, int berthCount)
    {
        this.calls = calls;
        channel = new OccupiedTimes(2 * calls.Length);
        berths = [.. Enumerable.Range(0, berthCount).Select(_ => new OccupiedTimes(calls.Length))];
        cursors = new int[berthCount];
        steps = new int[calls.Length];
        berthOf = new int[calls.Length];
        Array.Fill(steps, CallOptions.None);
        Cost = calls.Sum(call => call.CostOfLeavingOut);
    }

    public int Cost { get; private set; }

    /// <summary>The steps tried so far, as a measure of time that does not depend on the machine.</summary>
    public long Work { get; private set; }

    public void CopyFrom(DraftPlan other)
    {
        channel.CopyFrom(other.channel);
        for (var i = 0; i < berths.Length; i++)
        {
            berths[i].CopyFrom(other.berths[i]);
        }

        Array.Copy(other.steps, steps, steps.Length);
        Array.Copy(other.berthOf, berthOf, berthOf.Length);
        Cost = other.Cost;
    }

    public int StepOf(int call) => steps[call];

    public int BerthOf(int call) => berthOf[call];

    public long ArrivalOf(int call) => calls[call].Requested + (steps[call] * StepTicks);

    public void TakeOut(int call)
    {
        var step = steps[call];
        if (step == CallOptions.None)
        {
            return;
        }

        var options = calls[call];
        var arrival = options.Requested + (step * StepTicks);
        channel.Remove(arrival - options.Transit[step]);
        channel.Remove(arrival + options.Stay);
        berths[berthOf[call]].Remove(arrival);
        steps[call] = CallOptions.None;
        Cost += options.CostOfLeavingOut - (step * options.CostPerStep);
    }

    public void Place(int call, int step, int berth)
    {
        var options = calls[call];
        var arrival = options.Requested + (step * StepTicks);
        var departure = arrival + options.Stay;
        channel.Add(arrival - options.Transit[step], arrival, 0);
        channel.Add(departure, departure + options.Transit[step], 0);
        berths[berth].Add(arrival, departure, options.Turnaround[step]);
        steps[call] = step;
        berthOf[call] = berth;
        Cost += (step * options.CostPerStep) - options.CostOfLeavingOut;
    }

    /// <summary>Places a call that is not in the plan at its earliest free slot from a step on, if there is one.</summary>
    public void PlaceEarliest(int call, int from)
    {
        var options = calls[call];
        var (inbound, outbound) = (0, 0);
        Array.Clear(cursors);
        var step = options.NextOpen[from];
        Work += WorkPerPlacement;
        while (step != CallOptions.None)
        {
            Work++;
            var arrival = options.Requested + (step * StepTicks);
            var transit = options.Transit[step];
            var free = channel.NextStart(ref inbound, arrival - transit, transit, 0) + transit;
            if (free == arrival)
            {
                free = channel.NextStart(ref outbound, arrival + options.Stay, transit, 0) - options.Stay;
            }

            if (free == arrival)
            {
                var berth = FindBerth(options, step, arrival, ref free);
                if (berth != CallOptions.None)
                {
                    Place(call, step, berth);
                    return;
                }
            }

            var next = (int)((free - options.Requested + StepTicks - 1) / StepTicks);
            step = next < options.Berths.Length ? options.NextOpen[next] : CallOptions.None;
        }
    }

    private int FindBerth(CallOptions options, int step, long arrival, ref long free)
    {
        var allowed = options.Berths[step];
        free = long.MaxValue / 2;
        for (var berth = 0; berth < berths.Length; berth++)
        {
            var next = berths[berth].NextStart(ref cursors[berth], arrival, options.Stay, options.Turnaround[step]);
            if (next == arrival)
            {
                if ((allowed & (1 << berth)) != 0)
                {
                    return berth;
                }

                next = arrival + 1;
            }

            free = next < free ? next : free;
        }

        return CallOptions.None;
    }

    /// <summary>Takes out every call that keeps another one from this slot.</summary>
    /// <returns>How many calls were taken out, listed at the start of the array.</returns>
    public int TakeOutConflicts(int call, int step, int berth, int[] taken)
    {
        var count = 0;
        for (var other = 0; other < calls.Length; other++)
        {
            if (steps[other] != CallOptions.None && InConflict(call, step, berth, other))
            {
                TakeOut(other);
                taken[count++] = other;
            }
        }

        return count;
    }

    /// <summary>How far the arrival or departure of a call is from a moment; what it wants counts when it is not placed.</summary>
    public long DistanceTo(int call, long moment)
    {
        var options = calls[call];
        if (steps[call] == CallOptions.None)
        {
            return Math.Abs(options.Requested - moment) / 3;
        }

        var arrival = options.Requested + (steps[call] * StepTicks);
        return Math.Min(Math.Abs(arrival - moment), Math.Abs(arrival + options.Stay - moment));
    }

    private bool InConflict(int call, int step, int berth, int other)
    {
        var (options, others) = (calls[call], calls[other]);
        var (transit, otherTransit) = (options.Transit[step], others.Transit[steps[other]]);
        var arrival = options.Requested + (step * StepTicks);
        var departure = arrival + options.Stay;
        var otherArrival = others.Requested + (steps[other] * StepTicks);
        var otherDeparture = otherArrival + others.Stay;

        var apart = Math.Max(options.Turnaround[step], others.Turnaround[steps[other]]);
        return Overlap(arrival - transit, arrival, otherArrival - otherTransit, otherArrival)
            || Overlap(arrival - transit, arrival, otherDeparture, otherDeparture + otherTransit)
            || Overlap(departure, departure + transit, otherArrival - otherTransit, otherArrival)
            || Overlap(departure, departure + transit, otherDeparture, otherDeparture + otherTransit)
            || (berthOf[other] == berth && Overlap(arrival, departure + apart, otherArrival, otherDeparture + apart));
    }

    private static bool Overlap(long start, long end, long otherStart, long otherEnd) =>
        start < otherEnd && otherStart < end;
}
