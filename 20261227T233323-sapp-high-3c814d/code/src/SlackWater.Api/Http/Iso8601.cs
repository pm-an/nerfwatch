using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>Times come in with any offset and leave in UTC.</summary>
public static class Iso8601
{
    public const string NotATime = "Expected an ISO 8601 time.";

    /// <summary>
    /// In UTC, to the microsecond the database keeps, so that what was checked is what gets stored.
    /// A time without an offset is taken as UTC.
    /// </summary>
    public static bool TryParse(ref Utf8JsonReader reader, out DateTimeOffset moment)
    {
        moment = default;
        if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTime(out var local))
        {
            return false;
        }

        if (local.Kind == DateTimeKind.Unspecified)
        {
            moment = new DateTimeOffset(local, TimeSpan.Zero);
        }
        else if (!reader.TryGetDateTimeOffset(out moment))
        {
            return false;
        }

        var ticks = moment.UtcTicks;
        moment = new DateTimeOffset(ticks - (ticks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
        return true;
    }

    public static bool TryParse(string text, out DateTimeOffset moment)
    {
        var reader = new Utf8JsonReader(JsonSerializer.SerializeToUtf8Bytes(text));
        reader.Read();
        return TryParse(ref reader, out moment);
    }

    public static string Format(DateTimeOffset moment) =>
        moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture);
}

public sealed class UtcJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Iso8601.TryParse(ref reader, out var moment) ? moment : throw new JsonException(Iso8601.NotATime);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Iso8601.Format(value));
}
