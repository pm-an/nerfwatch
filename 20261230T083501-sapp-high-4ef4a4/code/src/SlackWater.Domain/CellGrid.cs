namespace SlackWater.Domain;

/// <summary>Divides the time with a known tide into equal cells, so that the day plan search counts in small integers.</summary>
/// <remarks>
/// A cell is as long as the times allow, but never shorter than a minute. Times that do not fit are rounded outwards,
/// which can cost a minute of waiting but never breaks a rule.
/// </remarks>
internal sealed class CellGrid
{
    private readonly long _origin;
    private readonly long _cell;

    public CellGrid(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        _origin = state.Tides.Min(point => point.At.UtcTicks);
        var times = calls.SelectMany(call => new[] { call.Visit.RequestedArrival.UtcTicks - _origin, call.Visit.Stay.Ticks })
            .Concat(state.Rules.SelectMany(rules => new[] { rules.Transit.Ticks, rules.Turnaround.Ticks }));
        _cell = Math.Max(times.Aggregate(ArrivalSteps.Ticks, CommonDivisor), TimeSpan.TicksPerMinute);
        CellsPerStep = (int)(ArrivalSteps.Ticks / _cell);
        Count = CellBefore(state.Tides.Max(point => point.At.UtcTicks)) + 2;
    }

    public int Count { get; }

    public int CellsPerStep { get; }

    public int CellBefore(long time) => (int)((time - _origin) / _cell);

    public int CellAfter(long time) => CellsFor(time - _origin);

    public int CellsFor(long duration) => (int)((duration + _cell - 1) / _cell);

    private static long CommonDivisor(long left, long right)
    {
        while (right != 0)
        {
            (left, right) = (right, left % right);
        }

        return Math.Abs(left);
    }
}
