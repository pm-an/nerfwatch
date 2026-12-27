using System.Globalization;

namespace SlackWater.Api.Http;

/// <summary>Reads ISO 8601 times with any offset, or without one as UTC, and writes them in UTC with a Z.</summary>
internal static class UtcTime
{
    private const string OutputFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'";

    private static readonly string[] InputFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
        "yyyy-MM-dd'T'HH:mmK",
        "yyyy-MM-dd",
    ];

    public static bool TryParse(string? text, out DateTimeOffset time)
    {
        var isTime = DateTimeOffset.TryParseExact(
            text, InputFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out time);

        // The database keeps microseconds, so an answer before and after saving would differ without this.
        time = time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
        return isTime;
    }

    public static string Format(DateTimeOffset time) => time.UtcDateTime.ToString(OutputFormat, CultureInfo.InvariantCulture);
}
