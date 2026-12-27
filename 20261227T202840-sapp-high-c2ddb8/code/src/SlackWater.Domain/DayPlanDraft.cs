namespace SlackWater.Domain;

/// <summary>
/// A plan under construction. The channel and every berth keep their stays in order of time,
/// so the search for a free arrival can step over whole stays instead of single options.
/// </summary>
internal sealed class DayPlanDraft
{
    private const int LeftOut = -1;

    /// <summary>What copying a draft costs, in steps of the search for a free arrival.</summary>
    private const int WorkOfCopying = 30;

    private readonly DayPlanOptions[] calls;
    private readonly int[] options;
    private readonly int[] berths;
    private readonly Lane channel;
    private readonly Lane[] berthLanes;

    public DayPlanDraft(DayPlanOptions[] calls, int berthCount)
    {
        this.calls = calls;
        options = new int[calls.Length];
        berths = new int[calls.Length];
        Array.Fill(options, LeftOut);
        channel = new Lane(calls.Length * 2);
        berthLanes = [.. Enumerable.Range(0, berthCount).Select(_ => new Lane(calls.Length))];
        Cost = calls.Sum(call => call.CostOfLeavingOut);
    }

    public int Cost { get; private set; }

    /// <summary>A count of the steps taken so far, used to limit the search without a clock.</summary>
    public long Work { get; private set; }

    public bool IsPlaced(int call) => options[call] != LeftOut;

    public int OptionOf(int call) => options[call];

    public int BerthOf(int call) => berths[call];

    public int CostOf(int call) => calls[call].CostOf(options[call]);

    public long ArrivalOf(int call) =>
        IsPlaced(call) ? calls[call].Arrivals[options[call]] : calls[call].RequestedArrival.UtcTicks;

    public void CopyFrom(DayPlanDraft other)
    {
        Array.Copy(other.options, options, options.Length);
        Array.Copy(other.berths, berths, berths.Length);
        channel.CopyFrom(other.channel);
        for (var berth = 0; berth < berthLanes.Length; berth++)
        {
            berthLanes[berth].CopyFrom(other.berthLanes[berth]);
        }

        Cost = other.Cost;
        Work += WorkOfCopying;
    }

    public void Place(int call, int option, int berth)
    {
        var data = calls[call];
        var arrival = data.Arrivals[option];
        var leaves = arrival + data.Stay.Ticks;
        var transit = data.Transits[option];
        channel.Add(arrival - transit, arrival, 0, call);
        channel.Add(leaves, leaves + transit, 0, call);
        berthLanes[berth].Add(arrival, leaves, data.Turnarounds[option], call);
        options[call] = option;
        berths[call] = berth;
        Cost += data.Costs[option] - data.CostOfLeavingOut;
    }

    public void Remove(int call)
    {
        if (!IsPlaced(call))
        {
            return;
        }

        channel.Remove(call);
        channel.Remove(call);
        berthLanes[berths[call]].Remove(call);
        Cost += calls[call].CostOfLeavingOut - CostOf(call);
        options[call] = LeftOut;
    }

    /// <summary>Removes every call that is in the way of this option.</summary>
    public void MakeRoom(int call, int option, int berth)
    {
        var data = calls[call];
        var arrival = data.Arrivals[option];
        var leaves = arrival + data.Stay.Ticks;
        var transit = data.Transits[option];
        RemoveWhile(channel, arrival - transit, arrival, 0);
        RemoveWhile(channel, leaves, leaves + transit, 0);
        RemoveWhile(berthLanes[berth], arrival, leaves, data.Turnarounds[option]);
    }

    /// <summary>
    /// Places a call at its first free option. Of the free berths it takes the one with the least idle time before the stay,
    /// or any when <paramref name="anyBerth"/> is given.
    /// </summary>
    public void PlaceEarliest(int call, Random? anyBerth)
    {
        var data = calls[call];
        var arrivals = data.Arrivals;
        var option = 0;
        while (option < arrivals.Length)
        {
            Work++;
            var arrival = arrivals[option];
            var transit = data.Transits[option];
            var leaves = arrival + data.Stay.Ticks;
            var channelFree = channel.FreeFrom(arrival - transit, arrival, 0);
            if (channelFree != Lane.Free)
            {
                option = data.NextFrom(option, channelFree + data.ShortestTransit);
                continue;
            }

            channelFree = channel.FreeFrom(leaves, leaves + transit, 0);
            if (channelFree != Lane.Free)
            {
                option = data.NextFrom(option, channelFree - data.Stay.Ticks);
                continue;
            }

            var berth = FreeBerth(data, option, anyBerth, out var berthFree);
            if (berth >= 0)
            {
                Place(call, option, berth);
                return;
            }

            option = data.NextFrom(option, berthFree);
        }
    }

    private int FreeBerth(DayPlanOptions data, int option, Random? anyBerth, out long nextFree)
    {
        var arrival = data.Arrivals[option];
        var leaves = arrival + data.Stay.Ticks;
        var turnaround = data.Turnarounds[option];
        var fits = data.Fits[option];
        var best = -1;
        var bestScore = long.MinValue;
        nextFree = long.MaxValue;
        foreach (var berth in data.Berths)
        {
            var lane = berthLanes[berth];
            var free = lane.FreeFrom(arrival, leaves, turnaround);
            if (free != Lane.Free)
            {
                nextFree = Math.Min(nextFree, free);
                continue;
            }

            nextFree = arrival;
            if (fits[berth])
            {
                var score = anyBerth?.Next() ?? lane.EndBefore(arrival);
                if (best < 0 || score > bestScore)
                {
                    best = berth;
                    bestScore = score;
                }
            }
        }

        return best;
    }

    private void RemoveWhile(Lane lane, long from, long to, long gap)
    {
        for (var call = lane.FirstIn(from, to, gap); call >= 0; call = lane.FirstIn(from, to, gap))
        {
            Remove(call);
        }
    }
}
