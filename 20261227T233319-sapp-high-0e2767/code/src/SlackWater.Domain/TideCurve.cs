namespace SlackWater.Domain;

/// <summary>The water level between known high and low waters.</summary>
internal sealed class TideCurve
{
    private const int Millimetres = 3;

    private readonly DateTimeOffset[] _times;
    private readonly decimal[] _heights;

    public TideCurve(IEnumerable<TidePoint> points)
    {
        var ordered = points.OrderBy(point => point.At).ToArray();
        _times = [.. ordered.Select(point => point.At)];
        _heights = [.. ordered.Select(point => point.Height)];
    }

    public decimal? HeightAt(DateTimeOffset at)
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

        var (start, end) = (_times[next - 1], _times[next]);
        var (from, to) = (_heights[next - 1], _heights[next]);
        var phase = Math.PI * ((at - start) / (end - start));
        return Round(((from + to) / 2) + ((from - to) / 2 * (decimal)Math.Cos(phase)));
    }

    /// <summary>The lowest level in the period, or null when the points do not cover all of it.</summary>
    public decimal? LowestDuring(Period period)
    {
        // Between two points the level only rises or only falls, so the ends and the points inside are enough.
        if (HeightAt(period.From) is not { } lowest || HeightAt(period.To) is not { } atEnd)
        {
            return null;
        }

        lowest = Math.Min(lowest, atEnd);
        for (var index = FirstAfter(period.From); index < _times.Length && _times[index] < period.To; index++)
        {
            lowest = Math.Min(lowest, Round(_heights[index]));
        }

        return lowest;
    }

    private int FirstAfter(DateTimeOffset at)
    {
        var index = Array.BinarySearch(_times, at);
        return index < 0 ? ~index : index + 1;
    }

    private static decimal Round(decimal height) => Math.Round(height, Millimetres, MidpointRounding.AwayFromZero);
}
