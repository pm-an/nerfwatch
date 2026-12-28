using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

/// <summary>The JSON settings that show in the OpenAPI document, so the controllers and the document share them.</summary>
internal static class JsonContract
{
    public static void Apply(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
