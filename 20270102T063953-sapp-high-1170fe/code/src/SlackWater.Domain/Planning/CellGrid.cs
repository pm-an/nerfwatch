namespace SlackWater.Domain.Planning;

/// <summary>
/// Maps moments to whole cells of one size, so that the search works with small integers.
/// When the times do not share a cell of at least a minute, moments are rounded down and every
/// separation gets one cell of slack, which keeps the plan valid.
/// </summary>
internal sealed class CellGrid
{
    private static readonly TimeSpan SmallestCell = TimeSpan.FromMinutes(1);

    private readonly DateTimeOffset origin;
    private readonly long cellTicks;

    public CellGrid(IReadOnlyList<DayCall> calls, IReadOnlyList<HarbourRules> rules)
    {
        origin = calls.Min(call => call.Visit.RequestedArrival);
        var shared = ArrivalSteps.Size.Ticks;
        foreach (var call in calls)
        {
            shared = CommonDivisor(shared, (call.Visit.RequestedArrival - origin).Ticks);
            shared = CommonDivisor(shared, call.Visit.Stay.Ticks);
        }

        foreach (var version in rules)
        {
            shared = CommonDivisor(shared, version.Transit.Ticks);
            shared = CommonDivisor(shared, version.Turnaround.Ticks);
        }

        Slack = shared < SmallestCell.Ticks ? 1 : 0;
        cellTicks = Math.Max(shared, SmallestCell.Ticks);
        CellsPerStep = (int)(ArrivalSteps.Size.Ticks / cellTicks);
    }

    public int Slack { get; }

    public int CellsPerStep { get; }

    public int CellOf(DateTimeOffset at) => (int)Math.Floor((decimal)(at - origin).Ticks / cellTicks);

    /// <summary>The number of cells that is at least this long.</summary>
    public int CellsFor(TimeSpan duration) => (int)Math.Ceiling((decimal)duration.Ticks / cellTicks);

    private static long CommonDivisor(long left, long right)
    {
        while (right != 0)
        {
            (left, right) = (right, left % right);
        }

        return left;
    }
}
