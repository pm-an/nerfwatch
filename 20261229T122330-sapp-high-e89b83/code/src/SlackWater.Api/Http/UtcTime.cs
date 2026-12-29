using System.Globalization;

namespace SlackWater.Api.Http;

/// <summary>ISO 8601 as the API reads and writes it. A time without an offset is in UTC, like all times of the harbour.</summary>
internal static class UtcTime
{
    private const string WrittenFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'";

    private static readonly string[] _readFormats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd"];

    public static bool TryRead(string? text, out DateTimeOffset time)
    {
        var isTime = DateTimeOffset.TryParseExact(
            text,
            _readFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out time);

        // PostgreSQL keeps microseconds: a finer time would be judged differently from how it is saved.
        time = time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
        return isTime;
    }

    public static string Write(DateTimeOffset time) =>
        time.ToUniversalTime().ToString(WrittenFormat, CultureInfo.InvariantCulture);
}
