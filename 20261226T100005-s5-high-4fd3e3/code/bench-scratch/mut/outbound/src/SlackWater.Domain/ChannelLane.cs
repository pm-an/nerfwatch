namespace SlackWater.Domain;

/// <summary>
/// The transit starts that placed calls block, for transits of one length on one 5-minute raster.
/// Calls whose times differ by whole steps share a lane.
/// </summary>
internal sealed record ChannelLane(long Transit, long Origin, ulong[] Blocked)
{
    public int StepOf(long start) => (int)((start - Origin) / ArrivalSteps.Ticks);

    /// <summary>The starts whose transit would overlap the given one. Transits that only touch do not overlap.</summary>
    public BlockedRun RunFor(long from, long to)
    {
        var first = StepOf(from - Transit) + 1;
        return new BlockedRun(Blocked, first, ArrivalSteps.RoundUp(to - Origin) - first);
    }
}
