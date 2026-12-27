namespace SlackWater.Application.Common;

internal static class Moments
{
    /// <summary>Moves a time and stops at the edges of the calendar, so that no accepted input can overflow.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset time, TimeSpan by) =>
        new(Math.Clamp(time.UtcTicks + by.Ticks, 0, DateTimeOffset.MaxValue.UtcTicks), TimeSpan.Zero);
}
