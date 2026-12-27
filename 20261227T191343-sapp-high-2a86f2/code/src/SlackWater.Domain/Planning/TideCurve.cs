namespace SlackWater.Domain.Planning;

internal sealed class TideCurve
{
    private const int MillimetreDecimals = 3;

    private readonly long[] times;
    private readonly decimal[] heights;

    public TideCurve(IEnumerable<TidePoint> points)
    {
        var ordered = points.OrderBy(point => point.At).ToArray();
        times = [.. ordered.Select(point => point.At.UtcTicks)];
        heights = [.. ordered.Select(point => ToMillimetres(point.Height))];
    }

    public bool Covers(Period period) => times.Length > 0 && times[0] <= period.Start && period.End <= times[^1];

    public decimal? HeightAt(long moment) => Covers(new Period(moment, moment)) ? KnownHeightAt(moment) : null;

    /// <summary>The curve only turns at its points, so the lowest height is at an end of the period or at a point inside it.</summary>
    public decimal LowestIn(Period period)
    {
        var lowest = Math.Min(KnownHeightAt(period.Start), KnownHeightAt(period.End));
        for (var index = IndexAtOrAfter(period.Start); index < times.Length && times[index] < period.End; index++)
        {
            lowest = Math.Min(lowest, heights[index]);
        }

        return lowest;
    }

    private decimal KnownHeightAt(long moment)
    {
        var next = IndexAtOrAfter(moment);
        if (times[next] == moment)
        {
            return heights[next];
        }

        var (before, after) = ((double)heights[next - 1], (double)heights[next]);
        var progress = (double)(moment - times[next - 1]) / (times[next] - times[next - 1]);
        return ToMillimetres((decimal)(((before + after) / 2) + ((before - after) / 2 * Math.Cos(Math.PI * progress))));
    }

    private int IndexAtOrAfter(long moment)
    {
        var index = Array.BinarySearch(times, moment);
        return index >= 0 ? index : ~index;
    }

    private static decimal ToMillimetres(decimal height) => Math.Round(height, MillimetreDecimals, MidpointRounding.AwayFromZero);
}
