namespace SlackWater.Domain;

internal sealed class TideTable
{
    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideTable(IReadOnlyList<TidePoint> points)
    {
        var sorted = points.OrderBy(point => point.At).ToArray();
        _times = [.. sorted.Select(point => point.At.UtcTicks)];
        _heights = [.. sorted.Select(point => point.Height)];
    }

    public bool Covers(Interval period) => _times.Length > 0 && period.Start >= _times[0] && period.End <= _times[^1];

    /// <summary>Height rounded to millimetres, or null outside the known points.</summary>
    public decimal? HeightAt(long ticks)
    {
        if (!Covers(new Interval(ticks, ticks)))
        {
            return null;
        }

        var found = Array.BinarySearch(_times, ticks);
        if (found >= 0)
        {
            return Millimetres(_heights[found]);
        }

        var next = ~found;
        var before = (double)_heights[next - 1];
        var after = (double)_heights[next];
        var share = (double)(ticks - _times[next - 1]) / (_times[next] - _times[next - 1]);
        return Millimetres((decimal)((before + after) / 2 + (before - after) / 2 * Math.Cos(Math.PI * share)));
    }

    /// <summary>
    /// The lowest height in a covered period. The curve is monotonic between two points,
    /// so only the ends and the points inside can be lowest.
    /// </summary>
    public decimal Lowest(Interval period)
    {
        var lowest = Math.Min(HeightAt(period.Start)!.Value, HeightAt(period.End)!.Value);
        var found = Array.BinarySearch(_times, period.Start);
        for (var index = found >= 0 ? found : ~found; index < _times.Length && _times[index] < period.End; index++)
        {
            lowest = Math.Min(lowest, Millimetres(_heights[index]));
        }

        return lowest;
    }

    private static decimal Millimetres(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
