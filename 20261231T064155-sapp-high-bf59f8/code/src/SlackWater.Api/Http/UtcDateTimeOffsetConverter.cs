using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>Reads ISO 8601 times with any offset, or none for UTC, and writes them in UTC with "Z".</summary>
internal sealed class UtcDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public const string NotATime = "The value is not an ISO 8601 time.";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            if (reader.TryGetDateTime(out var local) && local.Kind == DateTimeKind.Unspecified)
            {
                return Stored(new DateTimeOffset(local, TimeSpan.Zero));
            }

            if (reader.TryGetDateTimeOffset(out var value))
            {
                return Stored(value);
            }
        }

        throw new JsonException(NotATime);
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);

    /// <summary>In UTC and no finer than the database keeps it, so that an answer equals what is read back.</summary>
    private static DateTimeOffset Stored(DateTimeOffset value) =>
        new(value.UtcTicks - (value.UtcTicks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
}
