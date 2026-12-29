using System.Globalization;

namespace SlackWater.Api.Http;

/// <summary>ISO 8601 times with any offset, read as UTC to the microsecond the database keeps.</summary>
internal static class IsoTime
{
    private static readonly string[] Formats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK"];

    public static DateTimeOffset? Parse(string? text)
    {
        const DateTimeStyles styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        if (!DateTimeOffset.TryParseExact(text, Formats, CultureInfo.InvariantCulture, styles, out var time))
        {
            return null;
        }

        return time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
