namespace SlackWater.Domain;

internal sealed class TideCurve
{
    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideCurve(IReadOnlyList<TidePoint> points)
    {
        var sorted = points.OrderBy(point => point.At).ToArray();
        _times = [.. sorted.Select(point => point.At.UtcTicks)];
        _heights = [.. sorted.Select(point => point.Height)];
    }

    public bool Covers(Period period) =>
        _times.Length > 0 && _times[0] <= period.Start && period.End <= _times[^1];

    public decimal? HeightAt(long time) => Covers(new Period(time, time)) ? Interpolate(time) : null;

    /// <summary>The lowest water in a covered period. Between two points the tide only rises or only falls.</summary>
    public decimal Lowest(Period period)
    {
        var lowest = Math.Min(Interpolate(period.Start), Interpolate(period.End));
        var index = Array.BinarySearch(_times, period.Start);
        for (var i = index < 0 ? ~index : index + 1; i < _times.Length && _times[i] < period.End; i++)
        {
            lowest = Math.Min(lowest, ToMillimetres(_heights[i]));
        }

        return lowest;
    }

    private decimal Interpolate(long time)
    {
        var index = Array.BinarySearch(_times, time);
        if (index >= 0)
        {
            return ToMillimetres(_heights[index]);
        }

        var next = ~index;
        var from = (double)_heights[next - 1];
        var to = (double)_heights[next];
        var phase = Math.PI * (time - _times[next - 1]) / (_times[next] - _times[next - 1]);
        return ToMillimetres((decimal)(((from + to) / 2) + ((from - to) / 2 * Math.Cos(phase))));
    }

    private static decimal ToMillimetres(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
