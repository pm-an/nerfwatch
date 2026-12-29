using System.Globalization;

namespace SlackWater.Application.Common;

public static class Timeline
{
    /// <summary>Moves a time, stopping at the ends of the calendar.</summary>
    public static DateTimeOffset Shift(this DateTimeOffset value, TimeSpan by)
    {
        var ticks = Math.Clamp(value.UtcTicks + by.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks);
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }

    public static string ToText(this DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture);
}
