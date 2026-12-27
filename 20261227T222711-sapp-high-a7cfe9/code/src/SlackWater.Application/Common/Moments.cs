namespace SlackWater.Application.Common;

internal static class Moments
{
    /// <summary>Adds without running off either end of time.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset moment, TimeSpan by) =>
        new(Math.Clamp(moment.UtcTicks + by.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks), TimeSpan.Zero);
}
