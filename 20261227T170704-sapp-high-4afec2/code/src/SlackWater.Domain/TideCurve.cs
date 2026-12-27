namespace SlackWater.Domain;

/// <summary>The water level between the known high and low waters.</summary>
internal sealed class TideCurve
{
    private const int HeightDecimals = 3;

    private readonly long[] times;
    private readonly decimal[] heights;

    public TideCurve(IReadOnlyList<TidePoint> points)
    {
        var ordered = points.OrderBy(point => point.At).ToArray();
        times = Array.ConvertAll(ordered, point => point.At.UtcTicks);
        heights = Array.ConvertAll(ordered, point => point.Height);
    }

    public bool Covers(TimeRange range) => times.Length > 0 && times[0] <= range.From && range.To <= times[^1];

    public decimal? HeightAt(long at)
    {
        if (!Covers(new TimeRange(at, at)))
        {
            return null;
        }

        var next = Array.BinarySearch(times, at);
        return next >= 0 ? Round(heights[next]) : Interpolate(~next, at);
    }

    /// <summary>
    /// The lowest level in a covered range. Between two points the water only rises or only falls,
    /// so it is found at an end of the range or at a point inside it.
    /// </summary>
    public decimal LowestIn(TimeRange range)
    {
        var lowest = Math.Min(Known(range.From), Known(range.To));
        for (var index = FirstAfter(range.From); index < times.Length && times[index] < range.To; index++)
        {
            lowest = Math.Min(lowest, Round(heights[index]));
        }

        return lowest;
    }

    private decimal Known(long at) =>
        HeightAt(at) ?? throw new ArgumentOutOfRangeException(nameof(at), "The tide points do not cover this moment.");

    private int FirstAfter(long at)
    {
        var index = Array.BinarySearch(times, at);
        return index >= 0 ? index + 1 : ~index;
    }

    private decimal Interpolate(int next, long at)
    {
        var (before, after) = (heights[next - 1], heights[next]);
        var progress = (double)(at - times[next - 1]) / (times[next] - times[next - 1]);
        return Round(((before + after) / 2) + ((before - after) / 2 * (decimal)Math.Cos(Math.PI * progress)));
    }

    private static decimal Round(decimal height) => Math.Round(height, HeightDecimals, MidpointRounding.AwayFromZero);
}
