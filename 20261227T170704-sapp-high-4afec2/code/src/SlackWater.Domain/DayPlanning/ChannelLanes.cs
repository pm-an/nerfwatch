namespace SlackWater.Domain.DayPlanning;

/// <summary>Puts options on as few lanes as their arrival minutes and transit times allow.</summary>
internal sealed class ChannelLanes
{
    private readonly Dictionary<(long Phase, long Transit), ChannelLane> lanes = [];
    private readonly long origin;
    private readonly int cells;

    public ChannelLanes(IReadOnlyList<DayOption> options)
    {
        if (options.Count > 0)
        {
            origin = options.Min(option => option.EntryAt(0));
            cells = StepMath.FirstAfter(options.Max(option => option.ExitAt(ArrivalWindow.Steps)) - origin);
        }

        Options = [.. options.Select(Lay)];
        foreach (var option in Options)
        {
            option.BerthConflicts = Array.ConvertAll(Options, present => new BerthConflict(option.Source, present.Source));
        }

        All = [.. lanes.Values];
    }

    public LaidOption[] Options { get; }

    public ChannelLane[] All { get; }

    private LaidOption Lay(DayOption option, int index)
    {
        var (entryLane, entryCell) = Find(option.EntryAt(0), option.Transit);
        var (exitLane, exitCell) = Find(option.ExitAt(0), option.Transit);
        return new LaidOption(option, index, entryLane, entryCell, exitLane, exitCell);
    }

    private (ChannelLane Lane, int Cell) Find(long start, long transit)
    {
        var (cell, phase) = Math.DivRem(start - origin, ArrivalWindow.Step.Ticks);
        if (!lanes.TryGetValue((phase, transit), out var lane))
        {
            lane = new ChannelLane(origin + phase, transit, cells);
            lanes.Add((phase, transit), lane);
        }

        return (lane, (int)cell);
    }
}
