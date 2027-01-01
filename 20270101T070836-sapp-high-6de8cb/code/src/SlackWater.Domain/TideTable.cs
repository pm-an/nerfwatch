namespace SlackWater.Domain;

internal sealed class TideTable
{
    private readonly DateTimeOffset[] times;
    private readonly decimal[] heights;

    public TideTable(IReadOnlyList<TidePoint> points)
    {
        var ordered = points.OrderBy(point => point.At).ToArray();
        times = Array.ConvertAll(ordered, point => point.At);
        heights = Array.ConvertAll(ordered, point => point.Height);
    }

    public bool Covers(Interval span) => times.Length > 0 && times[0] <= span.From && times[^1] >= span.To;

    public decimal? HeightAt(DateTimeOffset at) => Covers(new Interval(at, at)) ? Rounded(at) : null;

    /// <summary>The lowest height in a covered span. The tide only turns at its points.</summary>
    public decimal Lowest(Interval span)
    {
        var lowest = Math.Min(Rounded(span.From), Rounded(span.To));
        for (var index = IndexAfter(span.From); index < times.Length && times[index] < span.To; index++)
        {
            lowest = Math.Min(lowest, Math.Round(heights[index], 3, MidpointRounding.AwayFromZero));
        }

        return lowest;
    }

    private int IndexAfter(DateTimeOffset at)
    {
        var found = Array.BinarySearch(times, at);
        return found >= 0 ? found + 1 : ~found;
    }

    private decimal Rounded(DateTimeOffset at)
    {
        var next = IndexAfter(at);
        if (next == times.Length)
        {
            return Math.Round(heights[^1], 3, MidpointRounding.AwayFromZero);
        }

        var previous = next - 1;
        var part = (double)(at - times[previous]).Ticks / (times[next] - times[previous]).Ticks;
        var mean = (heights[previous] + heights[next]) / 2;
        var amplitude = (heights[previous] - heights[next]) / 2;
        return Math.Round(mean + (amplitude * (decimal)Math.Cos(Math.PI * part)), 3, MidpointRounding.AwayFromZero);
    }
}
