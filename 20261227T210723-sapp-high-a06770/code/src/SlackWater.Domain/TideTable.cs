namespace SlackWater.Domain;

internal sealed class TideTable
{
    private readonly long[] _times;
    private readonly double[] _heights;

    public TideTable(IReadOnlyList<TidePoint> points)
    {
        var ordered = points.OrderBy(point => point.At).ToArray();
        _times = Array.ConvertAll(ordered, point => point.At.UtcTicks);
        _heights = Array.ConvertAll(ordered, point => (double)point.Height);
    }

    public bool Covers(Period period) => _times.Length > 0 && _times[0] <= period.Start && _times[^1] >= period.End;

    /// <summary>Height rounded to millimetres, or null when the points do not cover the moment.</summary>
    public decimal? HeightAt(long at)
    {
        if (!Covers(new Period(at, at)))
        {
            return null;
        }

        var index = Array.BinarySearch(_times, at);
        if (index >= 0)
        {
            return Round(_heights[index]);
        }

        var next = ~index;
        var (t1, h1, t2, h2) = (_times[next - 1], _heights[next - 1], _times[next], _heights[next]);
        var phase = Math.PI * (at - t1) / (t2 - t1);
        return Round(((h1 + h2) / 2) + ((h1 - h2) / 2 * Math.Cos(phase)));
    }

    /// <summary>The lowest height in a period that the points cover.</summary>
    public decimal LowestIn(Period period)
    {
        // The curve is monotone between two points, so only the ends and the points inside can be lowest.
        var lowest = Math.Min(HeightAt(period.Start)!.Value, HeightAt(period.End)!.Value);
        var index = Array.BinarySearch(_times, period.Start);
        for (var i = index >= 0 ? index : ~index; i < _times.Length && _times[i] <= period.End; i++)
        {
            lowest = Math.Min(lowest, Round(_heights[i]));
        }

        return lowest;
    }

    private static decimal Round(double height) => Math.Round((decimal)height, 3, MidpointRounding.AwayFromZero);
}
