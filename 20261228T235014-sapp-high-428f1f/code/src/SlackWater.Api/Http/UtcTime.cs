using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace SlackWater.Api.Http;

/// <summary>Reads ISO 8601 times with any offset as UTC. A time without an offset counts as UTC.</summary>
internal static class UtcTime
{
    public static bool TryRead(ref Utf8JsonReader reader, out DateTimeOffset time)
    {
        time = default;
        if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTimeOffset(out var withOffset))
        {
            return false;
        }

        var hasOffset = !reader.TryGetDateTime(out var local) || local.Kind != DateTimeKind.Unspecified;
        time = AtStoredPrecision(hasOffset ? withOffset.UtcTicks : local.Ticks);
        return true;
    }

    public static bool TryParse(string text, [NotNullWhen(true)] out DateTimeOffset? time)
    {
        var reader = new Utf8JsonReader(JsonSerializer.SerializeToUtf8Bytes(text));
        reader.Read();
        time = TryRead(ref reader, out var read) ? read : null;
        return time is not null;
    }

    /// <summary>The database keeps microseconds. Anything finer would come back different from what was sent.</summary>
    private static DateTimeOffset AtStoredPrecision(long ticks) =>
        new(ticks - (ticks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
}
