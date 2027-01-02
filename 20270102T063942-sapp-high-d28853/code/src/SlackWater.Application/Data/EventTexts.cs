using System.Globalization;

namespace SlackWater.Application.Data;

internal static class EventTexts
{
    public const string Cancelled = "Cancelled";

    public static string Requested(DateTimeOffset arrival) => $"Requested arrival {Moment(arrival)}";

    public static string Planned(string berthCode, DateTimeOffset arrival) => $"Berth {berthCode}, arrival {Moment(arrival)}";

    public static string Closed(string reason) => $"Closure: {reason}";

    private static string Moment(DateTimeOffset moment) =>
        moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm'Z'", CultureInfo.InvariantCulture);
}
