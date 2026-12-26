namespace SlackWater.Domain;

/// <summary>Chooses which calls to take out of the plan together and in which order to put them back.</summary>
internal sealed class MoveSelector(WaitingCall[] calls, DaySchedule schedule, Random random)
{
    public static double CostlySeedChance = 0.5;
    public static double PinChance = 0.5;
    public static double RetryChance = 0.5;
    public static int LargestExtra = 2;
    public static int LargestNeighbourhood = 20;
    public static long WidestMargin = 5 * TimeSpan.TicksPerHour;
    public static long LongestHeadStart = 3 * TimeSpan.TicksPerHour;
    public static int OrderCount = 5;

    private readonly int[] moved = new int[calls.Length];
    private readonly long[] order = new long[calls.Length];

    /// <summary>The calls to take out, among them every call without a slot.</summary>
    public ReadOnlySpan<int> Moved => moved.AsSpan(0, Count);

    public int Count { get; private set; }

    /// <summary>The slot the first moved call must take, if any.</summary>
    public Placement Pinned { get; private set; }

    /// <param name="costs">The cost of each call now.</param>
    /// <param name="costMark">A random point below the total cost. The call it falls on is the costly one to help.</param>
    public void Select(long[] costs, long costMark)
    {
        var seed = random.NextDouble() < CostlySeedChance ? PickCostly(costs, costMark) : random.Next(calls.Length);
        Pinned = random.NextDouble() < PinChance ? PickEarlierSlot(seed) : Placement.None;
        if (Pinned.Exists)
        {
            SelectConflicts(seed);
        }
        else
        {
            SelectNeighbours(seed);
        }

        PutFirst(seed);
        AddCallsWithoutSlot(seed);
        Shuffle(Pinned.Exists ? 1 : 0);
    }

    private static int PickCostly(long[] costs, long mark)
    {
        var call = 0;
        while (mark >= costs[call])
        {
            mark -= costs[call++];
        }

        return call;
    }

    private Placement PickEarlierSlot(int seed)
    {
        var call = calls[seed];
        var groupIndex = random.Next(call.Groups.Length);
        var group = call.Groups[groupIndex];
        var berth = random.Next(group.Berths.Count);
        var current = schedule.PlacementOf(seed);
        var before = current.Exists ? current.Step : ArrivalSteps.Count;
        var share = random.NextDouble();
        var step = ArrivalSteps.NextSet(group.Steps[berth], call.FirstStep + (int)((before - call.FirstStep) * share * share));
        return step < before ? new Placement(step, groupIndex, berth) : Placement.None;
    }

    private void SelectConflicts(int seed)
    {
        Count = schedule.CopyConflicts(seed, Pinned, moved);
        for (var extra = random.Next(LargestExtra + 1); extra > 0; extra--)
        {
            var call = random.Next(calls.Length);
            if (schedule.PlacementOf(call).Exists && !Moved.Contains(call))
            {
                moved[Count++] = call;
            }
        }
    }

    /// <summary>Some of the calls alongside around a moment at which the seed would rather have come in.</summary>
    private void SelectNeighbours(int seed)
    {
        var call = calls[seed];
        var delay = schedule.PlacementOf(seed).Exists ? schedule.ArrivalOf(seed) - call.Requested : ArrivalSteps.Count * ArrivalSteps.Ticks;
        var arrival = call.Requested + (long)(random.NextDouble() * delay);
        var from = arrival - random.NextInt64(WidestMargin);
        var to = arrival + call.Stay + random.NextInt64(WidestMargin);
        var near = schedule.CopyCallsBetween(from, to, moved);
        Count = Math.Min(near, random.Next(LargestNeighbourhood));
        for (var index = 0; index < Count; index++)
        {
            Swap(index, random.Next(index, near));
        }
    }

    private void PutFirst(int seed)
    {
        var index = Moved.IndexOf(seed);
        if (index < 0)
        {
            index = Count++;
            moved[index] = seed;
        }

        Swap(0, index);
    }

    private void AddCallsWithoutSlot(int seed)
    {
        for (var call = 0; call < calls.Length; call++)
        {
            if (call != seed && !schedule.PlacementOf(call).Exists && random.NextDouble() < RetryChance)
            {
                moved[Count++] = call;
            }
        }
    }

    private void Shuffle(int start)
    {
        var kind = random.Next(OrderCount);
        for (var index = start; index < Count; index++)
        {
            order[index] = OrderKey(calls[moved[index]], kind);
        }

        Array.Sort(order, moved, start, Count - start);
    }

    private long OrderKey(WaitingCall call, int kind) => kind switch
    {
        0 => random.Next(),
        1 => call.Requested,
        2 => ((long)-call.Priority << 32) + random.Next(),
        3 => call.Requested - (long)(call.Priority * random.NextDouble() * LongestHeadStart),
        _ => -(long)(call.Priority * (0.5 + random.NextDouble()) * TimeSpan.TicksPerDay * TimeSpan.TicksPerSecond / (call.Stay + 1)),
    };

    private void Swap(int first, int second) => (moved[first], moved[second]) = (moved[second], moved[first]);
}
