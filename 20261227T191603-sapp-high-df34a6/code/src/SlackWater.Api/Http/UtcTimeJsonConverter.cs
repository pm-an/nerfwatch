using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>Reads any ISO 8601 time and writes UTC with a Z.</summary>
internal sealed class UtcTimeJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (!reader.TryGetDateTime(out var time) || !reader.TryGetDateTimeOffset(out var withOffset))
        {
            throw new JsonException();
        }

        // Without an offset the reader would take the time zone of the server.
        var utc = time.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : withOffset.UtcDateTime;
        return new DateTimeOffset(utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMicrosecond)));
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);
}
