using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class HttpApi
{
    public static IServiceCollection AddHttpApi(this IServiceCollection services)
    {
        services.AddControllers().AddJsonOptions(options =>
        {
            Configure(options.JsonSerializerOptions);
            options.JsonSerializerOptions.Converters.Add(new UtcDateTimeOffsetConverter());
        });

        // The OpenAPI document is built from these options; the converter above would hide the date format from it.
        services.ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions));
        services.AddProblemDetails();
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Slack Water";
            document.Info.Version = "1";
            return Task.CompletedTask;
        }));
        return services;
    }

    private static void Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
    }
}
