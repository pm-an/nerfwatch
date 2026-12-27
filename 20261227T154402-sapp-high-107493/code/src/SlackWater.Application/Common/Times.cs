namespace SlackWater.Application.Common;

internal static class Times
{
    /// <summary>Adds a span, stopping at the ends of the calendar instead of failing.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset moment, TimeSpan span) =>
        new(Math.Clamp(moment.UtcTicks + span.Ticks, 0, DateTimeOffset.MaxValue.UtcTicks), TimeSpan.Zero);
}
