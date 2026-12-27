namespace SlackWater.Domain;

internal sealed class TideCurve
{
    private const int Millimetres = 3;

    private readonly long[] times;
    private readonly double[] heights;

    public TideCurve(IReadOnlyList<TidePoint> tides)
    {
        var sorted = tides.OrderBy(point => point.At).ToArray();
        times = Array.ConvertAll(sorted, point => point.At.UtcTicks);
        heights = Array.ConvertAll(sorted, point => (double)point.Height);
    }

    public bool Covers(long from, long to) => times.Length > 0 && from >= times[0] && to <= times[^1];

    public decimal? HeightAt(long at) => Covers(at, at) ? Rounded(at) : null;

    /// <summary>The lowest water between two covered moments. The curve only turns at tide points.</summary>
    public decimal Lowest(long from, long to)
    {
        var low = Math.Min(Rounded(from), Rounded(to));
        var found = Array.BinarySearch(times, from);
        for (var i = found >= 0 ? found + 1 : ~found; i < times.Length && times[i] < to; i++)
        {
            low = Math.Min(low, Round(heights[i]));
        }

        return low;
    }

    private decimal Rounded(long at)
    {
        var found = Array.BinarySearch(times, at);
        if (found >= 0)
        {
            return Round(heights[found]);
        }

        var next = ~found;
        var (h1, h2) = (heights[next - 1], heights[next]);
        var phase = (double)(at - times[next - 1]) / (times[next] - times[next - 1]);
        return Round(((h1 + h2) / 2) + ((h1 - h2) / 2 * Math.Cos(Math.PI * phase)));
    }

    private static decimal Round(double height) => Math.Round((decimal)height, Millimetres, MidpointRounding.AwayFromZero);
}
