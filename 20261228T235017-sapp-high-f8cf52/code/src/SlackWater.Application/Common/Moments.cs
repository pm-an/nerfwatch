namespace SlackWater.Application.Common;

internal static class Moments
{
    /// <summary>Moves a time, stopping at the ends of the calendar.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset moment, TimeSpan by) =>
        new(
            Math.Clamp(moment.UtcTicks + by.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks),
            TimeSpan.Zero);
}
