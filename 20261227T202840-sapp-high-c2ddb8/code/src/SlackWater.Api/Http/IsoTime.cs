using System.Globalization;

namespace SlackWater.Api.Http;

/// <summary>Reads any ISO 8601 offset and always answers in UTC. A time without an offset is taken as UTC.</summary>
internal static class IsoTime
{
    private const string WriteFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";
    private static readonly string[] ReadFormats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd"];

    public static bool TryParse(string? text, out DateTimeOffset time)
    {
        var isTime = DateTimeOffset.TryParseExact(
            text,
            ReadFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var exact);

        // The database keeps microseconds. Dropping the rest here lets the rules see the time that is saved.
        time = exact.AddTicks(-(exact.Ticks % TimeSpan.TicksPerMicrosecond));
        return isTime;
    }

    public static string Format(DateTimeOffset time) =>
        time.ToUniversalTime().ToString(WriteFormat, CultureInfo.InvariantCulture);
}
