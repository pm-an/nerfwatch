using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class ApiJson
{
    /// <summary>Used for the controllers and for the OpenAPI document, which would otherwise describe other shapes.</summary>
    public static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
