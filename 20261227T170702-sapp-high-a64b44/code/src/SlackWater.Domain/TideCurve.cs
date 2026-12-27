namespace SlackWater.Domain;

/// <summary>The tide between the first and the last known high or low water.</summary>
internal sealed class TideCurve
{
    private const int MillimetreDecimals = 3;

    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideCurve(IEnumerable<TidePoint> points)
    {
        TidePoint[] ordered = [.. points.OrderBy(point => point.At)];
        _times = [.. ordered.Select(point => point.At.UtcTicks)];
        _heights = [.. ordered.Select(point => point.Height)];
    }

    public bool Covers(Period period) => _times.Length > 0 && _times[0] <= period.Start && period.End <= _times[^1];

    /// <summary>Height rounded to millimetres, or null when the points do not cover the moment.</summary>
    public decimal? HeightAt(long moment)
    {
        if (!Covers(new Period(moment, moment)))
        {
            return null;
        }

        var before = LastPointAtOrBefore(moment);
        return Round(before == _times.Length - 1 ? _heights[before] : Interpolate(before, moment));
    }

    /// <summary>The lowest height in a covered period.</summary>
    public decimal LowestIn(Period period)
    {
        var lowest = Math.Min(CoveredHeightAt(period.Start), CoveredHeightAt(period.End));
        for (var i = LastPointAtOrBefore(period.Start) + 1; i < _times.Length && _times[i] < period.End; i++)
        {
            lowest = Math.Min(lowest, Round(_heights[i]));
        }

        return lowest;
    }

    private static decimal Round(decimal height) => Math.Round(height, MillimetreDecimals, MidpointRounding.AwayFromZero);

    private decimal CoveredHeightAt(long moment) =>
        HeightAt(moment) ?? throw new InvalidOperationException("The tide is not known at this moment.");

    private decimal Interpolate(int before, long moment)
    {
        var after = before + 1;
        var progress = (double)(moment - _times[before]) / (_times[after] - _times[before]);
        var mean = (_heights[before] + _heights[after]) / 2;
        var swing = (_heights[before] - _heights[after]) / 2;
        return mean + (decimal)((double)swing * Math.Cos(Math.PI * progress));
    }

    private int LastPointAtOrBefore(long moment)
    {
        var next = Array.BinarySearch(_times, moment);
        if (next < 0)
        {
            return ~next - 1;
        }

        while (next + 1 < _times.Length && _times[next + 1] == moment)
        {
            next++;
        }

        return next;
    }
}
