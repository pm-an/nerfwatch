namespace SlackWater.Domain;

internal sealed class TideTable
{
    private const int MillimetreDigits = 3;

    private readonly long[] _times;
    private readonly decimal[] _heights;

    public TideTable(IReadOnlyList<TidePoint> tides)
    {
        var points = tides.OrderBy(point => point.At).ToList();
        _times = [.. points.Select(point => point.At.UtcTicks)];
        _heights = [.. points.Select(point => point.Height)];
    }

    public bool Covers(Period period) =>
        _times.Length > 0 && period.IsWithin(new Period(_times[0], _times[^1]));

    public decimal? HeightAt(long at)
    {
        var index = Array.BinarySearch(_times, at);
        if (index >= 0)
        {
            return Round(_heights[index]);
        }

        var next = ~index;
        return next == 0 || next == _times.Length ? null : Between(next - 1, next, at);
    }

    /// <summary>The lowest rounded height in a covered period: the tide only turns at its points.</summary>
    public decimal Lowest(Period period)
    {
        var lowest = Math.Min(CoveredHeight(period.From), CoveredHeight(period.To));
        var index = Array.BinarySearch(_times, period.From);
        for (var i = index < 0 ? ~index : index; i < _times.Length && _times[i] < period.To; i++)
        {
            lowest = Math.Min(lowest, Round(_heights[i]));
        }

        return lowest;
    }

    private static decimal Round(decimal height) => Math.Round(height, MillimetreDigits, MidpointRounding.AwayFromZero);

    private decimal CoveredHeight(long at) =>
        HeightAt(at) ?? throw new ArgumentOutOfRangeException(nameof(at), "The tide points do not cover this moment.");

    private decimal Between(int before, int after, long at)
    {
        var passed = (double)(at - _times[before]) / (_times[after] - _times[before]);
        var middle = (_heights[before] + _heights[after]) / 2;
        var swing = (_heights[before] - _heights[after]) / 2;
        return Round(middle + (swing * (decimal)Math.Cos(Math.PI * passed)));
    }
}
