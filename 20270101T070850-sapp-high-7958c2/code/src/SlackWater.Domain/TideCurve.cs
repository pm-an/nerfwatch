namespace SlackWater.Domain;

internal sealed class TideCurve(IEnumerable<TidePoint> points)
{
    private const int MillimetreDecimals = 3;

    private readonly TidePoint[] _points = [.. points.OrderBy(point => point.At)];

    public bool Covers(Interval period) =>
        _points.Length > 0 && _points[0].At.UtcTicks <= period.Start && period.End <= _points[^1].At.UtcTicks;

    public decimal? HeightAt(long moment) => Covers(new Interval(moment, moment)) ? KnownHeightAt(moment) : null;

    /// <summary>The curve only turns at a tide point, so the lowest water is at an edge of the period or at a point inside it.</summary>
    public decimal LowestIn(Interval period)
    {
        var lowest = Math.Min(KnownHeightAt(period.Start), KnownHeightAt(period.End));
        for (var i = FirstAfter(period.Start); i < _points.Length && _points[i].At.UtcTicks < period.End; i++)
        {
            lowest = Math.Min(lowest, Rounded(_points[i].Height));
        }

        return lowest;
    }

    private static decimal Rounded(decimal height) => Math.Round(height, MillimetreDecimals, MidpointRounding.AwayFromZero);

    private decimal KnownHeightAt(long moment)
    {
        var next = FirstAfter(moment);
        if (next == _points.Length)
        {
            return Rounded(_points[^1].Height);
        }

        var (from, to) = (_points[next - 1], _points[next]);
        var progress = (double)(moment - from.At.UtcTicks) / (to.At.UtcTicks - from.At.UtcTicks);
        var swing = (decimal)Math.Cos(Math.PI * progress);
        return Rounded(((from.Height + to.Height) / 2) + ((from.Height - to.Height) / 2 * swing));
    }

    private int FirstAfter(long moment)
    {
        var (low, high) = (0, _points.Length);
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_points[middle].At.UtcTicks <= moment)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
