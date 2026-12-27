using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Results;

namespace SlackWater.Api.Http;

/// <summary>Reads ISO 8601 with any offset, and writes UTC with Z.</summary>
internal sealed class IsoTime : JsonConverter<DateTimeOffset>
{
    private static readonly string[] Formats = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mmK"];

    public static DateTimeOffset? Parse(string? text)
    {
        if (!DateTimeOffset.TryParseExact(
            text,
            Formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var time))
        {
            return null;
        }

        // The database keeps microseconds; rules are checked on the time as it will be stored.
        return time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Parse(reader.GetString()) ?? throw new JsonException(Messages.NotATime);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.UtcDateTime);
    }
}
