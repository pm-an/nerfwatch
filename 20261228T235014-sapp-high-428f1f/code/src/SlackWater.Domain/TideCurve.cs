namespace SlackWater.Domain;

/// <summary>The tide as a continuous curve through the high and low waters.</summary>
internal sealed class TideCurve(IEnumerable<TidePoint> points)
{
    private const int MillimetreDecimals = 3;

    private readonly TidePoint[] points = [.. points.OrderBy(point => point.At)];

    public bool Covers(Period span) =>
        points.Length > 0 && points[0].At.UtcTicks <= span.Start && span.End <= points[^1].At.UtcTicks;

    public decimal? HeightAt(long at)
    {
        var next = FirstPointAtOrAfter(at);
        if (next == points.Length)
        {
            return null;
        }

        if (points[next].At.UtcTicks == at)
        {
            return RoundToMillimetres(points[next].Height);
        }

        return next == 0 ? null : HeightBetween(points[next - 1], points[next], at);
    }

    /// <summary>The curve only turns at a tide point, so the lowest water is at one of those or at an end of the span.</summary>
    public decimal? LowestDuring(Period span)
    {
        var lowest = Lower(HeightAt(span.Start), HeightAt(span.End));
        for (var i = FirstPointAtOrAfter(span.Start); i < points.Length && points[i].At.UtcTicks < span.End; i++)
        {
            lowest = Lower(lowest, RoundToMillimetres(points[i].Height));
        }

        return lowest;
    }

    private static decimal? Lower(decimal? first, decimal? second) => first < second ? first : second;

    private static decimal HeightBetween(TidePoint before, TidePoint after, long at)
    {
        var start = before.At.UtcTicks;
        var progress = (double)(at - start) / (after.At.UtcTicks - start);
        var middle = (before.Height + after.Height) / 2;
        var swing = (before.Height - after.Height) / 2;
        return RoundToMillimetres(middle + (swing * (decimal)Math.Cos(Math.PI * progress)));
    }

    private static decimal RoundToMillimetres(decimal height) =>
        Math.Round(height, MillimetreDecimals, MidpointRounding.AwayFromZero);

    private int FirstPointAtOrAfter(long at)
    {
        var low = 0;
        var high = points.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (points[middle].At.UtcTicks < at)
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
