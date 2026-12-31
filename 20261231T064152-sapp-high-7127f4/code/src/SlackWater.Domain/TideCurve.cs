namespace SlackWater.Domain;

internal sealed class TideCurve(IReadOnlyList<TidePoint> tides)
{
    private readonly TidePoint[] points = [.. tides.OrderBy(point => point.At)];

    public decimal? HeightAt(DateTimeOffset at)
    {
        if (points.Length == 0 || at < points[0].At || at > points[^1].At)
        {
            return null;
        }

        var next = FirstPointFrom(at);
        return points[next].At == at ? RoundToMillimetres(points[next].Height) : Between(points[next - 1], points[next], at);
    }

    /// <summary>The lowest height in the period, or null when the points do not cover all of it.</summary>
    public decimal? LowestIn(Period period)
    {
        // The curve rises or falls all the way between two points, so its lowest value is at an end or at a point.
        if (HeightAt(period.From) is not { } first || HeightAt(period.To) is not { } last)
        {
            return null;
        }

        var lowest = Math.Min(first, last);
        for (var index = FirstPointFrom(period.From); index < points.Length && points[index].At < period.To; index++)
        {
            lowest = Math.Min(lowest, RoundToMillimetres(points[index].Height));
        }

        return lowest;
    }

    private static decimal Between(TidePoint before, TidePoint after, DateTimeOffset at)
    {
        var progress = (at - before.At) / (after.At - before.At);
        var middle = (double)(before.Height + after.Height) / 2;
        var amplitude = (double)(before.Height - after.Height) / 2;
        return RoundToMillimetres((decimal)(middle + (amplitude * Math.Cos(Math.PI * progress))));
    }

    private static decimal RoundToMillimetres(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);

    private int FirstPointFrom(DateTimeOffset at)
    {
        var low = 0;
        var high = points.Length;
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
