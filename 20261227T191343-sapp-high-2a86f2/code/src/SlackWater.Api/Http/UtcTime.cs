using System.Globalization;

namespace SlackWater.Api.Http;

internal static class UtcTime
{
    private static readonly string[] Formats =
    [
        "yyyy-MM-dd'T'HH:mmK",
        "yyyy-MM-dd'T'HH:mm:ssK",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
    ];

    /// <summary>
    /// Reads an ISO 8601 time in any offset, or in UTC when it has none. PostgreSQL keeps microseconds, so finer digits are
    /// dropped here: a plan is then checked with the time that is stored.
    /// </summary>
    public static bool TryParse(string? text, out DateTimeOffset time)
    {
        const DateTimeStyles Utc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        var isTime = DateTimeOffset.TryParseExact(text, Formats, CultureInfo.InvariantCulture, Utc, out time);
        time = time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
        return isTime;
    }
}
