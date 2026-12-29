using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal sealed class UtcTimeJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        UtcTime.TryRead(ref reader, out var time) ? time : throw new JsonException(ApiTexts.BadTime);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);
}
