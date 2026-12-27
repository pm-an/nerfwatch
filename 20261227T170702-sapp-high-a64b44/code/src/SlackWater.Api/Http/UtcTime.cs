using System.Globalization;

namespace SlackWater.Api.Http;

/// <summary>Times as the API reads and writes them. A time without an offset is in UTC, whatever the clock of the server says.</summary>
internal static class UtcTime
{
    private const string WrittenFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    private static readonly string[] _readFormats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd"];

    public static bool TryParse(string? text, out DateTimeOffset time)
    {
        const DateTimeStyles utc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        var isTime = DateTimeOffset.TryParseExact(text, _readFormats, CultureInfo.InvariantCulture, utc, out time);

        // The database keeps microseconds. A finer time would come back changed.
        time = time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
        return isTime;
    }

    public static string Write(DateTimeOffset time) =>
        time.ToUniversalTime().ToString(WrittenFormat, CultureInfo.InvariantCulture);
}
