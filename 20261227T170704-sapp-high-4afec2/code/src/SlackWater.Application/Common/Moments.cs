namespace SlackWater.Application.Common;

internal static class Moments
{
    /// <summary>Adds without leaving the years a moment can hold, because a request may ask for any of them.</summary>
    public static DateTimeOffset AddWithinCalendar(this DateTimeOffset moment, TimeSpan span) =>
        new(Math.Clamp(moment.UtcTicks + span.Ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks), TimeSpan.Zero);
}
