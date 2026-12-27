namespace SlackWater.Domain;

/// <summary>The tide between known high and low waters.</summary>
internal sealed class TideCurve(IEnumerable<TidePoint> points)
{
    private const int HeightDecimals = 3;

    private readonly TidePoint[] _points = [.. points.OrderBy(point => point.At)];

    public bool Covers(Period period) =>
        _points.Length > 0 && _points[0].At.UtcTicks <= period.From && period.To <= _points[^1].At.UtcTicks;

    /// <summary>The height at a moment the points cover.</summary>
    public decimal HeightAt(long at)
    {
        var next = FirstPointAtOrAfter(at);
        var after = _points[next];
        if (after.At.UtcTicks == at)
        {
            return Round(after.Height);
        }

        var before = _points[next - 1];
        var progress = (double)(at - before.At.UtcTicks) / (after.At.UtcTicks - before.At.UtcTicks);
        var middle = (double)(before.Height + after.Height) / 2;
        var swing = (double)(before.Height - after.Height) / 2;
        return Round((decimal)(middle + (swing * Math.Cos(Math.PI * progress))));
    }

    /// <summary>The lowest height in a covered period. The tide only turns at its points, so they and the ends are enough.</summary>
    public decimal LowestDuring(Period period)
    {
        var lowest = Math.Min(HeightAt(period.From), HeightAt(period.To));
        for (var index = FirstPointAtOrAfter(period.From); _points[index].At.UtcTicks < period.To; index++)
        {
            lowest = Math.Min(lowest, Round(_points[index].Height));
        }

        return lowest;
    }

    private static decimal Round(decimal height) => Math.Round(height, HeightDecimals, MidpointRounding.AwayFromZero);

    private int FirstPointAtOrAfter(long at)
    {
        var (low, high) = (0, _points.Length - 1);
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_points[middle].At.UtcTicks < at)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
