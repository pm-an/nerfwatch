namespace SlackWater.Domain.Planning;

internal sealed class TideCurve
{
    private readonly long[] times;
    private readonly decimal[] heights;

    public TideCurve(IReadOnlyList<TidePoint> tides)
    {
        TidePoint[] sorted = [.. tides.OrderBy(point => point.At)];
        times = Array.ConvertAll(sorted, point => point.At.UtcTicks);
        heights = Array.ConvertAll(sorted, point => point.Height);
    }

    public bool Covers(long from, long to) => times.Length > 0 && times[0] <= from && to <= times[^1];

    public decimal? HeightAt(long at) => Covers(at, at) ? Interpolate(at) : null;

    /// <summary>The lowest height in a covered period. The curve only turns at tide points.</summary>
    public decimal Lowest(Period period)
    {
        var lowest = Math.Min(Interpolate(period.Start), Interpolate(period.End));
        var first = Array.BinarySearch(times, period.Start);
        for (var i = first < 0 ? ~first : first; i < times.Length && times[i] < period.End; i++)
        {
            lowest = Math.Min(lowest, Round(heights[i]));
        }

        return lowest;
    }

    private decimal Interpolate(long at)
    {
        var index = Array.BinarySearch(times, at);
        if (index >= 0)
        {
            return Round(heights[index]);
        }

        var next = ~index;
        var from = (double)heights[next - 1];
        var to = (double)heights[next];
        var phase = (double)(at - times[next - 1]) / (times[next] - times[next - 1]);
        return Round((decimal)(((from + to) / 2) + ((from - to) / 2 * Math.Cos(Math.PI * phase))));
    }

    private static decimal Round(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
