namespace SlackWater.Domain;

/// <summary>The tide between known high and low waters.</summary>
internal sealed class TideCurve(IEnumerable<TidePoint> points)
{
    private const int MillimetreDigits = 3;

    private readonly TidePoint[] points = [.. points.OrderBy(point => point.At)];

    public bool Covers(Period period) =>
        points.Length > 0 && points[0].At <= period.From && points[^1].At >= period.To;

    public decimal? HeightAt(DateTimeOffset at)
    {
        var next = FirstAtOrAfter(at);
        if (next == points.Length)
        {
            return null;
        }

        if (points[next].At == at)
        {
            return RoundToMillimetres(points[next].Height);
        }

        return next == 0 ? null : HeightBetween(points[next - 1], points[next], at);
    }

    /// <summary>The lowest height in a period that the points cover.</summary>
    public decimal LowestIn(Period period)
    {
        // The tide only turns at a point, so no moment between points is lower than both sides of it.
        var lowest = Math.Min(HeightAt(period.From) ?? decimal.MinValue, HeightAt(period.To) ?? decimal.MinValue);
        for (var i = FirstAtOrAfter(period.From); i < points.Length && points[i].At < period.To; i++)
        {
            lowest = Math.Min(lowest, RoundToMillimetres(points[i].Height));
        }

        return lowest;
    }

    private static decimal HeightBetween(TidePoint before, TidePoint after, DateTimeOffset at)
    {
        var (from, to) = ((double)before.Height, (double)after.Height);
        var phase = Math.PI * ((at - before.At) / (after.At - before.At));
        return RoundToMillimetres((decimal)(((from + to) / 2) + ((from - to) / 2 * Math.Cos(phase))));
    }

    private static decimal RoundToMillimetres(decimal height) =>
        Math.Round(height, MillimetreDigits, MidpointRounding.AwayFromZero);

    private int FirstAtOrAfter(DateTimeOffset at)
    {
        var (low, high) = (0, points.Length);
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (points[middle].At < at)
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
