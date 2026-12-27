namespace SlackWater.Application.Common;

internal static class TimeExtensions
{
    /// <summary>Moves a time but stops at the ends of the calendar, because a request may name any time.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset time, TimeSpan by) =>
        new(Math.Clamp(time.UtcTicks + by.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks), TimeSpan.Zero);
}
