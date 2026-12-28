using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>Reads times with any offset, or UTC when there is none, and writes them in UTC with a Z.</summary>
internal sealed class UtcTimeConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var time = reader.GetDateTime() is { Kind: DateTimeKind.Unspecified } withoutOffset
            ? new DateTimeOffset(withoutOffset, TimeSpan.Zero)
            : reader.GetDateTimeOffset().ToUniversalTime();

        // The database keeps microseconds. Without this the first answer would differ from all later ones.
        return time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);
}
