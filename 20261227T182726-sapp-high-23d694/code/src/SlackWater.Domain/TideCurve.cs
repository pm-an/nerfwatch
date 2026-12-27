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

    public bool Covers(Period period) => _times.Length > 0 && _times[0] <= period.Start && period.End <= _times[^1];

    public decimal? HeightAt(long at)
    {
        var index = Array.BinarySearch(_times, at);
        if (index >= 0)
        {
            return Round(_heights[index]);
        }

        var next = ~index;
        if (next == 0 || next == _times.Length)
        {
            return null;
        }

        var (before, after) = ((double)_heights[next - 1], (double)_heights[next]);
        var progress = (double)(at - _times[next - 1]) / (_times[next] - _times[next - 1]);
        return Round((decimal)(((before + after) / 2) + ((before - after) / 2 * Math.Cos(Math.PI * progress))));
    }

    /// <summary>
    /// The lowest height in a period, or null when it is not covered. The tide only turns at a tide point, so the lowest
    /// height is at one of these or at an edge of the period.
    /// </summary>
    public decimal? LowestDuring(Period period)
    {
        if (!Covers(period) || HeightAt(period.Start) is not { } start || HeightAt(period.End) is not { } end)
        {
            return null;
        }

        var lowest = Math.Min(start, end);
        for (var i = FirstAtOrAfter(period.Start); i < _times.Length && _times[i] < period.End; i++)
        {
            lowest = Math.Min(lowest, Round(_heights[i]));
        }

        return lowest;
    }

    private int FirstAtOrAfter(long at)
    {
        var index = Array.BinarySearch(_times, at);
        return index >= 0 ? index : ~index;
    }

    private static decimal Round(decimal height) => Math.Round(height, 3, MidpointRounding.AwayFromZero);
}
