namespace SlackWater.Domain;

internal sealed class TideCurve
{
    private const int Millimetres = 3;

    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideCurve(IReadOnlyList<TidePoint> points)
    {
        TidePoint[] sorted = [.. points.OrderBy(point => point.At)];
        _times = Array.ConvertAll(sorted, point => point.At.UtcTicks);
        _heights = Array.ConvertAll(sorted, point => point.Height);
    }

    public bool Covers(Period period) => _times.Length > 0 && period.Start >= _times[0] && period.End <= _times[^1];

    public decimal? HeightAt(long ticks) => Covers(new(ticks, ticks)) ? Interpolate(ticks) : null;

    /// <summary>The lowest height in a covered period: at one of its ends or at a tide point inside it.</summary>
    public decimal LowestDuring(Period period)
    {
        var lowest = Math.Min(Interpolate(period.Start), Interpolate(period.End));
        var index = Array.BinarySearch(_times, period.Start);
        for (var i = index < 0 ? ~index : index; i < _times.Length && _times[i] < period.End; i++)
        {
            lowest = Math.Min(lowest, Round(_heights[i]));
        }

        return lowest;
    }

    private decimal Interpolate(long ticks)
    {
        var index = Array.BinarySearch(_times, ticks);
        if (index >= 0)
        {
            return Round(_heights[index]);
        }

        var next = ~index;
        var (before, after) = ((double)_heights[next - 1], (double)_heights[next]);
        var phase = (double)(ticks - _times[next - 1]) / (_times[next] - _times[next - 1]);
        return Round((decimal)(((before + after) / 2) + ((before - after) / 2 * Math.Cos(Math.PI * phase))));
    }

    private static decimal Round(decimal height) => Math.Round(height, Millimetres, MidpointRounding.AwayFromZero);
}
