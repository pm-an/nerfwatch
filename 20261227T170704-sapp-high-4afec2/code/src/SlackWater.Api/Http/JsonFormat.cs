using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class JsonFormat
{
    /// <summary>Makes the serializer as strict as the types: nothing required may be missing or null, and no number may be text.</summary>
    public static void Apply(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new IsoTimeJsonConverter());
    }
}
