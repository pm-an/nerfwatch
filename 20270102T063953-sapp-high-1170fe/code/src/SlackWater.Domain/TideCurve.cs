namespace SlackWater.Domain;

internal sealed class TideCurve(IEnumerable<TidePoint> tides)
{
    private readonly TidePoint[] points = [.. tides.OrderBy(point => point.At)];

    public decimal? Height(DateTimeOffset at)
    {
        if (!Covers(new Period(at, at)))
        {
            return null;
        }

        var next = FirstPointAtOrAfter(at);
        return points[next].At == at ? Rounded(points[next].Height) : Between(points[next - 1], points[next], at);
    }

    /// <summary>The lowest height in the period, or null when the points do not cover it.</summary>
    public decimal? Lowest(Period period)
    {
        if (!Covers(period))
        {
            return null;
        }

        var lowest = Math.Min(Height(period.From)!.Value, Height(period.To)!.Value);
        for (var index = FirstPointAtOrAfter(period.From); index < points.Length && points[index].At < period.To; index++)
        {
            lowest = Math.Min(lowest, Rounded(points[index].Height));
        }

        return lowest;
    }

    public bool Covers(Period period) =>
        points.Length > 0 && points[0].At <= period.From && period.To <= points[^1].At;

    private int FirstPointAtOrAfter(DateTimeOffset at)
    {
        var low = 0;
        var high = points.Length - 1;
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

    private static decimal Between(TidePoint before, TidePoint after, DateTimeOffset at)
    {
        var progress = (at - before.At) / (after.At - before.At);
        var swing = (decimal)Math.Cos(Math.PI * progress);
        return Rounded(((before.Height + after.Height) / 2) + ((before.Height - after.Height) / 2 * swing));
    }

    private static decimal Rounded(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
