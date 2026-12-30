using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class JsonSetup
{
    /// <summary>Sets the JSON rules for the controllers and for the OpenAPI document, which cannot look inside the time converter.</summary>
    public static IServiceCollection AddStrictJson(this IServiceCollection services) =>
        services
            .ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions))
            .Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
            {
                options.AllowInputFormatterExceptionMessages = false;
                Configure(options.JsonSerializerOptions);
                options.JsonSerializerOptions.Converters.Add(new IsoTimeJsonConverter());
            });

    private static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
