namespace SlackWater.Domain;

internal sealed class TideTable(IReadOnlyList<TidePoint> tides)
{
    private readonly TidePoint[] points = [.. tides.OrderBy(point => point.At)];

    public bool Covers(Period period) =>
        points.Length > 0 && points[0].At.UtcTicks <= period.From && points[^1].At.UtcTicks >= period.To;

    public decimal? HeightAt(long at)
    {
        var next = FirstAfter(at);
        if (next == 0)
        {
            return null;
        }

        var before = points[next - 1];
        if (before.At.UtcTicks == at)
        {
            return RoundToMillimetres(before.Height);
        }

        return next == points.Length ? null : Between(before, points[next], at);
    }

    /// <summary>The lowest tide of a covered period: it only turns at a tide point, so its ends and the points inside suffice.</summary>
    public decimal LowestDuring(Period period)
    {
        var lowest = Math.Min(CoveredHeight(period.From), CoveredHeight(period.To));
        for (var index = FirstAfter(period.From); index < points.Length && points[index].At.UtcTicks < period.To; index++)
        {
            lowest = Math.Min(lowest, RoundToMillimetres(points[index].Height));
        }

        return lowest;
    }

    private static decimal Between(TidePoint from, TidePoint to, long at)
    {
        var phase = Math.PI * (at - from.At.UtcTicks) / (to.At.UtcTicks - from.At.UtcTicks);
        return RoundToMillimetres(((from.Height + to.Height) / 2) + ((from.Height - to.Height) / 2 * (decimal)Math.Cos(phase)));
    }

    private static decimal RoundToMillimetres(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);

    private decimal CoveredHeight(long at) =>
        HeightAt(at) ?? throw new InvalidOperationException("The tide points do not cover this moment.");

    private int FirstAfter(long at)
    {
        var low = 0;
        var high = points.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (points[middle].At.UtcTicks <= at)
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
