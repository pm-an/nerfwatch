namespace SlackWater.Application.Common;

internal static class Instants
{
    /// <summary>Moves a moment, stopping at the ends of the calendar instead of overflowing.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset moment, TimeSpan by)
    {
        var ticks = Math.Clamp(moment.UtcTicks + by.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks);
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}
