using System.Globalization;
using System.Text.RegularExpressions;

namespace SlackWater.Api.Http;

/// <summary>Times as the API speaks them: ISO 8601 with any offset in, UTC out. A time without an offset is UTC.</summary>
internal static partial class IsoTime
{
    private const string UtcFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'";

    public static bool TryParse(string? text, out DateTimeOffset moment)
    {
        moment = default;
        if (text is null || !Pattern().IsMatch(text)
            || !DateTimeOffset.TryParse(
                text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            return false;
        }

        // PostgreSQL keeps microseconds. Dropping the rest here keeps an answer equal to what is stored.
        moment = new DateTimeOffset(parsed.Ticks - (parsed.Ticks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
        return true;
    }

    public static string Format(DateTimeOffset moment) => moment.UtcDateTime.ToString(UtcFormat, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?)?\z", RegexOptions.ECMAScript)]
    private static partial Regex Pattern();
}
