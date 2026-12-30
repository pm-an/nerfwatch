namespace SlackWater.Domain.Planning;

/// <summary>Cosine interpolation between high and low waters. Times are UTC ticks, so no input can overflow a date.</summary>
internal sealed class TideCurve
{
    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideCurve(IReadOnlyList<TidePoint> points)
    {
        var sorted = points.OrderBy(point => point.At).ToArray();
        _times = Array.ConvertAll(sorted, point => point.At.UtcTicks);
        _heights = Array.ConvertAll(sorted, point => point.Height);
    }

    public bool Covers(long from, long to) => _times.Length > 0 && from >= _times[0] && to <= _times[^1];

    /// <summary>Height in millimetre precision at a covered moment.</summary>
    public decimal HeightAt(long at)
    {
        var index = Array.BinarySearch(_times, at);
        if (index >= 0)
        {
            return Math.Round(_heights[index], 3);
        }

        var next = ~index;
        var from = (double)_heights[next - 1];
        var to = (double)_heights[next];
        var phase = (double)(at - _times[next - 1]) / (_times[next] - _times[next - 1]);
        var height = ((from + to) / 2) + ((from - to) / 2 * Math.Cos(Math.PI * phase));
        return Math.Round((decimal)height, 3);
    }

    /// <summary>Lowest height in a covered period. The curve is monotone between points, so only ends and points count.</summary>
    public decimal LowestBetween(long from, long to)
    {
        var lowest = Math.Min(HeightAt(from), HeightAt(to));
        var index = Array.BinarySearch(_times, from);
        for (var i = index >= 0 ? index + 1 : ~index; i < _times.Length && _times[i] < to; i++)
        {
            lowest = Math.Min(lowest, Math.Round(_heights[i], 3));
        }

        return lowest;
    }
}
