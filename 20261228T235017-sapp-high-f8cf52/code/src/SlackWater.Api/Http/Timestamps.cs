using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>
/// Reads ISO 8601 times with any offset, taking one without as UTC, and writes them in UTC with Z.
/// </summary>
internal sealed class TimestampConverter : JsonConverter<DateTimeOffset>
{
    private const string NotATime = "The value is not an ISO 8601 time.";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && Read(ref reader) is { } moment
            ? moment
            : throw new JsonException(NotATime);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);

    /// <summary>A time from a query string, or null when it is missing or not a time.</summary>
    public static DateTimeOffset? Parse(string? text) =>
        DateTimeOffset.TryParse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var moment)
            ? moment
            : null;

    private static DateTimeOffset? Read(ref Utf8JsonReader reader)
    {
        if (!reader.TryGetDateTimeOffset(out var moment))
        {
            return null;
        }

        // Without an offset the reader would assume the zone of the server.
        if (reader.TryGetDateTime(out var written) && written.Kind == DateTimeKind.Unspecified)
        {
            moment = new DateTimeOffset(written, TimeSpan.Zero);
        }

        // The database keeps microseconds, so that is all the rules may see.
        var ticks = moment.UtcTicks;
        return new DateTimeOffset(ticks - (ticks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
    }
}
