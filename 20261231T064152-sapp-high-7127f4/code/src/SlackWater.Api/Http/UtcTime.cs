using System.Globalization;

namespace SlackWater.Api.Http;

/// <summary>ISO 8601 times as the contract has them: any offset in, UTC with Z out.</summary>
internal static class UtcTime
{
    private const string OutputFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";
    private const DateTimeStyles AsUtc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;

    private static readonly string[] InputFormats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd"];

    public static bool TryParse(string? text, out DateTimeOffset time)
    {
        var isTime = DateTimeOffset.TryParseExact(text, InputFormats, CultureInfo.InvariantCulture, AsUtc, out time);

        // PostgreSQL keeps microseconds. Cutting off the rest here makes the first answer equal to all later ones.
        time = time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
        return isTime;
    }

    public static string Format(DateTimeOffset time) => time.UtcDateTime.ToString(OutputFormat, CultureInfo.InvariantCulture);
}
