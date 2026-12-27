namespace SlackWater.Domain;

internal sealed class TideTable
{
    private const int Millimetres = 3;

    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideTable(IReadOnlyList<TidePoint> points)
    {
        var sorted = points.OrderBy(point => point.At).ToArray();
        _times = [.. sorted.Select(point => point.At.UtcTicks)];
        _heights = [.. sorted.Select(point => point.Height)];
    }

    public bool Covers(long from, long to) => _times.Length > 0 && from >= _times[0] && to <= _times[^1];

    /// <summary>The height at a covered moment, rounded to millimetres.</summary>
    public decimal HeightAt(long at)
    {
        var index = Array.BinarySearch(_times, at);
        if (index >= 0)
        {
            return Round(_heights[index]);
        }

        var next = ~index;
        var (from, to) = (_times[next - 1], _times[next]);
        var (high, low) = (_heights[next - 1], _heights[next]);
        var phase = Math.PI * (at - from) / (to - from);
        return Round(((high + low) / 2) + ((high - low) / 2 * (decimal)Math.Cos(phase)));
    }

    /// <summary>The lowest height in a covered period. The tide only turns at its points.</summary>
    public decimal Lowest(long from, long to)
    {
        var lowest = Math.Min(HeightAt(from), HeightAt(to));
        var index = Array.BinarySearch(_times, from);
        for (var i = index >= 0 ? index + 1 : ~index; i < _times.Length && _times[i] < to; i++)
        {
            lowest = Math.Min(lowest, Round(_heights[i]));
        }

        return lowest;
    }

    private static decimal Round(decimal height) => Math.Round(height, Millimetres, MidpointRounding.AwayFromZero);
}
