using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>ISO 8601 with any offset in, UTC out. A time without an offset is read as UTC.</summary>
internal static class IsoTime
{
    private static readonly string[] Formats =
    [
        "yyyy-MM-dd'T'HH:mmK",
        "yyyy-MM-dd'T'HH:mm:ssK",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
    ];

    public static DateTimeOffset? Parse(string? text)
    {
        if (!DateTimeOffset.TryParseExact(
            text, Formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time))
        {
            return null;
        }

        // The database keeps microseconds; finer input must not differ from what is read back.
        return time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}

internal sealed class UtcDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        (reader.TokenType == JsonTokenType.String ? IsoTime.Parse(reader.GetString()) : null)
            ?? throw new JsonException("Expected an ISO 8601 time.");

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);
}
