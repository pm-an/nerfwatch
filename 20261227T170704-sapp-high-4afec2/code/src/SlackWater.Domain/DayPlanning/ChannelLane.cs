namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// The channel as seen by transits of one length that start on one grid of 5-minute steps.
/// A set bit is a start that would meet a ship already there.
/// </summary>
internal sealed class ChannelLane(long firstStart, long transit, int cells)
{
    private readonly BitRow blocked = new(cells);

    public void Clear() => blocked.Clear();

    public void Block(long start, long length)
    {
        if (length > 0 && transit > 0)
        {
            blocked.SetRange(
                StepMath.FirstAfter(start - transit - firstStart),
                StepMath.LastBefore(start + length - firstStart));
        }
    }

    /// <summary>The 64 starts from a cell of the grid on.</summary>
    public ulong BlockedFrom(int cell) => blocked.Window(cell);
}
