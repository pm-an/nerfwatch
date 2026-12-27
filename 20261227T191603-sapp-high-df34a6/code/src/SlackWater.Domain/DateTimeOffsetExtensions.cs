namespace SlackWater.Domain;

public static class DateTimeOffsetExtensions
{
    /// <summary>Moves a moment and stops at the first or last moment that exists instead of failing.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset at, TimeSpan by)
    {
        if (by > DateTimeOffset.MaxValue - at)
        {
            return DateTimeOffset.MaxValue;
        }

        return by < DateTimeOffset.MinValue - at ? DateTimeOffset.MinValue : at + by;
    }
}
