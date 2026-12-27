namespace SlackWater.Application.Harbours;

internal static class MomentExtensions
{
    /// <summary>Adds a duration and stops at the first or last moment there is instead of failing.</summary>
    public static DateTimeOffset AddUpToLimit(this DateTimeOffset moment, TimeSpan duration) =>
        new(Math.Clamp(moment.UtcTicks + duration.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks), TimeSpan.Zero);
}
