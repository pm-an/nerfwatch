using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class JsonContract
{
    /// <summary>The controllers and the description of the API each have their own options, so both get this.</summary>
    public static void UseContract(this JsonSerializerOptions json)
    {
        json.NumberHandling = JsonNumberHandling.Strict;
        json.RespectNullableAnnotations = true;
        json.RespectRequiredConstructorParameters = true;
        json.Converters.Add(new IsoTimeJsonConverter());
        json.Converters.Add(new JsonStringEnumConverter());
    }
}
