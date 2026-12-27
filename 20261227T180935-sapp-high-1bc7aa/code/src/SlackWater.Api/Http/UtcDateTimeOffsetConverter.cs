using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>Reads any offset, takes a time without one as UTC, and writes UTC with Z.</summary>
internal sealed class UtcDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var moment = reader.GetDateTime() is { Kind: DateTimeKind.Unspecified } local
            ? new DateTimeOffset(local, TimeSpan.Zero)
            : reader.GetDateTimeOffset();
        return AsStored(moment);
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);

    /// <summary>PostgreSQL keeps microseconds, so finer parts are dropped before anything is checked or answered.</summary>
    private static DateTimeOffset AsStored(DateTimeOffset moment) =>
        new(moment.UtcTicks - (moment.UtcTicks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
}
