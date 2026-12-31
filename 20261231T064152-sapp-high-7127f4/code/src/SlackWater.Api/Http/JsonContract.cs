using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class JsonContract
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new UtcTimeJsonConverter());
    }
}
