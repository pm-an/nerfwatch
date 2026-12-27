namespace SlackWater.Domain;

/// <summary>The water height between high and low waters.</summary>
internal sealed class TideCurve(IReadOnlyList<TidePoint> tides)
{
    private readonly TidePoint[] _points = [.. tides.OrderBy(point => point.At)];
    private readonly long[] _times = [.. tides.Select(point => point.At.UtcTicks).Order()];

    public bool Covers(Interval period) =>
        _times.Length > 0 && _times[0] <= period.Start && period.End <= _times[^1];

    /// <summary>The height in millimetre steps at a covered moment.</summary>
    public decimal HeightAt(long ticks)
    {
        var index = Array.BinarySearch(_times, ticks);
        if (index >= 0)
        {
            return Rounded(_points[index].Height);
        }

        var after = ~index;
        var (from, to) = (_points[after - 1], _points[after]);
        var share = (double)(ticks - _times[after - 1]) / (_times[after] - _times[after - 1]);
        var middle = (from.Height + to.Height) / 2;
        var swing = (from.Height - to.Height) / 2;
        return Rounded(middle + (swing * (decimal)Math.Cos(Math.PI * share)));
    }

    /// <summary>The lowest height in a covered period. The curve only turns at its points.</summary>
    public decimal LowestIn(Interval period)
    {
        var lowest = Math.Min(HeightAt(period.Start), HeightAt(period.End));
        var index = Array.BinarySearch(_times, period.Start);
        for (var next = index < 0 ? ~index : index + 1; next < _times.Length && _times[next] < period.End; next++)
        {
            lowest = Math.Min(lowest, Rounded(_points[next].Height));
        }

        return lowest;
    }

    private static decimal Rounded(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
