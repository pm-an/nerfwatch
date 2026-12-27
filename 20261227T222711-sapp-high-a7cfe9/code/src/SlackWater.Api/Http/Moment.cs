using System.Globalization;

namespace SlackWater.Api.Http;

internal static class Moment
{
    /// <summary>
    /// Reads an ISO 8601 time with any offset, UTC when it has none, to the microsecond that the
    /// database keeps.
    /// </summary>
    public static bool TryParse(string? text, out DateTimeOffset moment)
    {
        moment = default;
        // The parser also takes other orders of day, month and year, so the date has to lead as ISO 8601 has it.
        if (text is not [_, _, _, _, '-', _, _, '-', _, _, ..]
            || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
            return false;
        }

        moment = new DateTimeOffset(parsed.UtcTicks - (parsed.UtcTicks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
        return true;
    }
}
