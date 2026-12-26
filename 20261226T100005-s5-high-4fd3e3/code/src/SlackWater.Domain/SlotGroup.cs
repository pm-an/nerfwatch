namespace SlackWater.Domain;

/// <summary>The slots of one call that share a transit and a turnaround time, valid beside the fixed stays.</summary>
internal sealed class SlotGroup(long transit, long turnaround)
{
    public long Transit { get; } = transit;

    public long Turnaround { get; } = turnaround;

    /// <summary>The steps at which at least one berth is valid.</summary>
    public ulong[] AnyBerth { get; } = new ulong[ArrivalSteps.Words];

    public List<int> Berths { get; } = [];

    /// <summary>The valid steps for each entry of <see cref="Berths"/>.</summary>
    public List<ulong[]> Steps { get; } = [];

    public void Allow(int berth, int step)
    {
        var index = Berths.IndexOf(berth);
        if (index < 0)
        {
            index = Berths.Count;
            Berths.Add(berth);
            Steps.Add(new ulong[ArrivalSteps.Words]);
        }

        var bit = 1UL << step;
        Steps[index][step >> ArrivalSteps.WordShift] |= bit;
        AnyBerth[step >> ArrivalSteps.WordShift] |= bit;
    }
}
