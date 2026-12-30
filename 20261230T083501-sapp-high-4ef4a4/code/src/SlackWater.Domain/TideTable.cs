namespace SlackWater.Domain;

internal sealed class TideTable
{
    private readonly TidePoint[] _points;
    private readonly long[] _times;

    public TideTable(IEnumerable<TidePoint> points)
    {
        _points = [.. points.OrderBy(point => point.At)];
        _times = [.. _points.Select(point => point.At.UtcTicks)];
    }

    public bool Covers(Period period) =>
        _times.Length > 0 && _times[0] <= period.Start && period.End <= _times[^1];

    /// <summary>Height rounded to millimetres, or null outside the known points.</summary>
    public decimal? HeightAt(long time)
    {
        var index = Array.BinarySearch(_times, time);
        if (index >= 0)
        {
            return Round(_points[index].Height);
        }

        var next = ~index;
        return next == 0 || next == _times.Length ? null : Between(next - 1, next, time);
    }

    /// <summary>Lowest height in a covered period. Between two points the tide only rises or only falls.</summary>
    public decimal Lowest(Period period)
    {
        var lowest = Math.Min(Known(period.Start), Known(period.End));
        var index = Array.BinarySearch(_times, period.Start);
        for (index = index < 0 ? ~index : index; index < _times.Length && _times[index] < period.End; index++)
        {
            lowest = Math.Min(lowest, Round(_points[index].Height));
        }

        return lowest;
    }

    private static decimal Round(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);

    private decimal Known(long time) =>
        HeightAt(time) ?? throw new ArgumentOutOfRangeException(nameof(time), "The tide is not known at this time.");

    private decimal Between(int before, int after, long time)
    {
        var passed = (double)(time - _times[before]) / (_times[after] - _times[before]);
        var middle = (double)(_points[before].Height + _points[after].Height) / 2;
        var swing = (double)(_points[before].Height - _points[after].Height) / 2;
        return Round((decimal)(middle + (swing * Math.Cos(Math.PI * passed))));
    }
}
