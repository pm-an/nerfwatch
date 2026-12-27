namespace SlackWater.Domain;

internal sealed class TideCurve
{
    private readonly DateTimeOffset[] times;
    private readonly decimal[] heights;

    public TideCurve(IReadOnlyList<TidePoint> tides)
    {
        var sorted = tides.OrderBy(tide => tide.At).ToArray();
        times = Array.ConvertAll(sorted, tide => tide.At);
        heights = Array.ConvertAll(sorted, tide => tide.Height);
    }

    public bool Covers(DateTimeOffset from, DateTimeOffset to) =>
        times.Length > 0 && times[0] <= from && times[^1] >= to;

    public decimal? HeightAt(DateTimeOffset at) => Covers(at, at) ? Interpolate(at) : null;

    /// <summary>The lowest height between two moments that the points cover.</summary>
    public decimal Lowest(Interval span)
    {
        var lowest = Math.Min(Interpolate(span.Start), Interpolate(span.End));
        // The curve is monotonic between two points, so only the points inside can be lower than the ends.
        for (var index = FirstAfter(span.Start); index < times.Length && times[index] < span.End; index++)
        {
            lowest = Math.Min(lowest, Round(heights[index]));
        }

        return lowest;
    }

    private decimal Interpolate(DateTimeOffset at)
    {
        var next = FirstAfter(at);
        if (next == times.Length)
        {
            return Round(heights[^1]);
        }

        var (earlier, later) = (heights[next - 1], heights[next]);
        var phase = (double)(at - times[next - 1]).Ticks / (times[next] - times[next - 1]).Ticks;
        // Rounding the cosine keeps its floating point noise from deciding a half millimetre.
        var cosine = (decimal)Math.Round(Math.Cos(Math.PI * phase), 12);
        return Round(((earlier + later) / 2) + ((earlier - later) / 2 * cosine));
    }

    private int FirstAfter(DateTimeOffset at)
    {
        var found = Array.BinarySearch(times, at);
        return found >= 0 ? found + 1 : ~found;
    }

    private static decimal Round(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
