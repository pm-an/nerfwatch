using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

/// <summary>Reads times with any offset and writes them in UTC. A time without an offset is UTC.</summary>
internal static class UtcTime
{
    private const DateTimeStyles Styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;

    public static bool TryRead(string? text, out DateTimeOffset time)
    {
        var isTime = DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, Styles, out var exact);

        // The database keeps microseconds. Dropping the rest here keeps what is checked equal to what is saved.
        time = new DateTimeOffset(exact.Ticks - (exact.Ticks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
        return isTime;
    }

    internal sealed class Converter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String
                && reader.TryGetDateTime(out _)
                && TryRead(reader.GetString(), out var time)
                ? time
                : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.UtcDateTime);
    }

    internal sealed class Binder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (TryRead(value.FirstValue, out var time))
            {
                bindingContext.Result = ModelBindingResult.Success(time);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, ProblemTexts.NotATime);
            }

            return Task.CompletedTask;
        }
    }
}
