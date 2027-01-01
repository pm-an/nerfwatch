using System.Globalization;

namespace SlackWater.Application.Common;

/// <summary>Reads and writes times the way the API promises: ISO 8601 with any offset in, UTC with Z out.</summary>
public static class UtcTime
{
    private const string OutputFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'";

    private static readonly string[] _inputFormats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd"];

    public static bool TryParse(string? text, out DateTimeOffset time)
    {
        var isValid = DateTimeOffset.TryParseExact(
            text,
            _inputFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var exact);

        // The database keeps microseconds, so an answer with more would differ from the next one.
        time = exact.AddTicks(-(exact.Ticks % TimeSpan.TicksPerMicrosecond));
        return isValid;
    }

    public static string Format(DateTimeOffset time) => time.UtcDateTime.ToString(OutputFormat, CultureInfo.InvariantCulture);
}
