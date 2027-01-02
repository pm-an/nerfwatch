namespace SlackWater.Domain;

public static class Moment
{
    /// <summary>Moves a moment and stops at the first or last moment that exists, because a request may name either.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset at, TimeSpan by) =>
        new(Math.Clamp(at.UtcTicks + by.Ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks), TimeSpan.Zero);
}
