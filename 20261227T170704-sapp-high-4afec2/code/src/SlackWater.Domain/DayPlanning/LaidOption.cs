namespace SlackWater.Domain.DayPlanning;

/// <summary>An option with its place in the channel lanes and the steps at which it cannot share a berth with another.</summary>
internal sealed class LaidOption(DayOption source, int index, ChannelLane entryLane, int entryCell, ChannelLane exitLane, int exitCell)
{
    public readonly DayOption Source = source;
    public readonly int Index = index;

    /// <summary>By the index of the option that is at the berth already.</summary>
    public BerthConflict[] BerthConflicts = [];

    /// <summary>The steps, 64 from the first on, that are open at any berth and find the channel free both ways.</summary>
    public ulong ReachableFrom(int first)
    {
        var open = Source.Open.Window(first);
        return open == 0 ? 0 : open & ~entryLane.BlockedFrom(entryCell + first) & ~exitLane.BlockedFrom(exitCell + first);
    }
}
