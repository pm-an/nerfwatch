namespace SlackWater.Domain;

internal sealed class TideTable
{
    private readonly long[] times;
    private readonly decimal[] heights;

    public TideTable(IReadOnlyList<TidePoint> points)
    {
        var sorted = points.OrderBy(point => point.At).ToArray();
        times = Array.ConvertAll(sorted, point => point.At.UtcTicks);
        heights = Array.ConvertAll(sorted, point => point.Height);
    }

    public bool Covers(long from, long to) => times.Length > 0 && times[0] <= from && times[^1] >= to;

    public decimal? Height(long at)
    {
        if (!Covers(at, at))
        {
            return null;
        }

        var index = Array.BinarySearch(times, at);
        return index >= 0 ? Millimetres(heights[index]) : Between(~index - 1, at);
    }

    /// <summary>The lowest water from one covered moment to another. The tide is monotonic between two points.</summary>
    public decimal Lowest(long from, long to)
    {
        var lowest = Math.Min(Height(from).GetValueOrDefault(), Height(to).GetValueOrDefault());
        var index = Array.BinarySearch(times, from);
        for (var i = index >= 0 ? index + 1 : ~index; i < times.Length && times[i] < to; i++)
        {
            lowest = Math.Min(lowest, Millimetres(heights[i]));
        }

        return lowest;
    }

    private decimal Between(int before, long at)
    {
        var first = (double)heights[before];
        var second = (double)heights[before + 1];
        var phase = (double)(at - times[before]) / (times[before + 1] - times[before]);
        var height = ((first + second) / 2) + ((first - second) / 2 * Math.Cos(Math.PI * phase));
        return Millimetres((decimal)height);
    }

    private static decimal Millimetres(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
