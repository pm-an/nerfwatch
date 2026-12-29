namespace SlackWater.Domain;

internal sealed class TideTable
{
    private readonly long[] _times;
    private readonly double[] _heights;

    public TideTable(IReadOnlyList<TidePoint> points)
    {
        var ordered = points.OrderBy(point => point.At).ToArray();
        _times = [.. ordered.Select(point => point.At.UtcTicks)];
        _heights = [.. ordered.Select(point => (double)point.Height)];
    }

    /// <summary>Height in millimetre precision, or null outside the known points.</summary>
    public decimal? Height(long ticks)
    {
        var index = Array.BinarySearch(_times, ticks);
        if (index >= 0)
        {
            return Millimetres(_heights[index]);
        }

        var next = ~index;
        if (next == 0 || next == _times.Length)
        {
            return null;
        }

        var (first, second) = (_heights[next - 1], _heights[next]);
        var phase = Math.PI * (ticks - _times[next - 1]) / (_times[next] - _times[next - 1]);
        return Millimetres(((first + second) / 2) + ((first - second) / 2 * Math.Cos(phase)));
    }

    /// <summary>The lowest height in the period, or null when the points do not cover it.</summary>
    public decimal? Lowest(Window period)
    {
        if (Height(period.Start) is not { } atStart || Height(period.End) is not { } atEnd)
        {
            return null;
        }

        // Between two points the tide only rises or only falls, so only the ends and the points inside can be lowest.
        var lowest = Math.Min(atStart, atEnd);
        var found = Array.BinarySearch(_times, period.Start);
        for (var index = found >= 0 ? found + 1 : ~found; index < _times.Length && _times[index] < period.End; index++)
        {
            lowest = Math.Min(lowest, Millimetres(_heights[index]));
        }

        return lowest;
    }

    private static decimal Millimetres(double height) => Math.Round((decimal)height, 3, MidpointRounding.AwayFromZero);
}
