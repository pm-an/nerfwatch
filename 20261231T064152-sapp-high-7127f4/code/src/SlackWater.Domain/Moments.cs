namespace SlackWater.Domain;

public static class Moments
{
    /// <summary>Moves a moment and stops at the first or last moment that exists, so that no request can overflow the calendar.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset moment, TimeSpan by) =>
        new(Math.Clamp(moment.UtcTicks + by.Ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks), TimeSpan.Zero);
}
